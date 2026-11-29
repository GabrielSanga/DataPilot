using System.Text.Json.Nodes;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using static DataPilot.Wpf.Compartilhado.ArquivoDeDados.Edicao;

namespace DataPilot.Wpf.Features.VincularSessao;

public sealed record OpcaoDemandaVinculo(string Id, string Texto, IReadOnlyList<string> Repositorios, string? RepositorioSugerido);

public sealed class VincularSessaoService(ArquivoDeDados arquivo)
{
    public IReadOnlyList<OpcaoDemandaVinculo> Opcoes(string pastaDeTrabalho) => arquivo.Carregar().Demandas.Where(d => !d.Arquivada && !RegrasDemanda.EhImplicita(d.Id)).Select(d => new OpcaoDemandaVinculo(d.Id, TextoExibicao.Limpar(d.Titulo), d.Repositorios.Select(r => r.Pasta).ToList(), d.Repositorios.Select(r => r.Pasta).FirstOrDefault(p => RegrasVinculo.PastaCoincide(pastaDeTrabalho, p)))).ToList();

    public Resultado Vincular(PedidoVinculo pedido, string demandaId, string pasta, string? rotulo, DateTimeOffset vinculadaEm)
    {
        if (!ValidadorEntrada.RepositorioValido(pasta)) return Resultado.Falha(ValidadorEntrada.MensagemRepositorio);
        if (!ValidadorEntrada.IdentificadorValido(pedido.SessionId)) return Resultado.Falha("Identificador de sessão inválido.");
        if (rotulo is not null && !ValidadorEntrada.RotuloValido(rotulo)) return Resultado.Falha(ValidadorEntrada.MensagemRotulo);

        using var edicao = arquivo.Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        var demanda = edicao.DemandaOuImplicita(demandaId);
        if (demanda is null) return Resultado.Falha($"O trabalho {demandaId} não existe.");
        if (EstaArquivada(demanda))
            return Resultado.Falha($"O trabalho {demandaId} está arquivado.");

        JsonObject? no = null;
        if (edicao.SessoesComId(pedido.SessionId).Any())
        {
            // Só a sessão registrada em "Sessões" pode ser movida; as de um trabalho continuam onde estão.
            var implicita = edicao.Demanda(RegrasDemanda.IdDemandaImplicita);
            if (!RegrasDemanda.EhImplicita(demandaId) && implicita is not null)
                no = Retirar(implicita, pedido.SessionId);
            if (no is null) return Resultado.Falha("Esta sessão já está registrada.");
        }

        var repo = ArquivoDeDados.Edicao.Repositorio(demanda, pasta) ?? NovoRepositorio(demanda, pasta);

        if (no is null)
        {
            AdicionarSessao(repo, pedido.Agente, pedido.SessionId, rotulo, vinculadaEm, vinculadaEm);
            return edicao.Gravar();
        }
        if (rotulo is not null) no["rotulo"] = rotulo;
        if (repo["sessoes"] is not JsonArray sessoes) repo["sessoes"] = sessoes = new JsonArray();
        sessoes.Add(no);
        return edicao.Gravar();
    }

    private static JsonObject? Retirar(JsonObject demanda, string sessionId)
    {
        if (demanda["repositorios"] is not JsonArray repos) return null;
        foreach (var repo in repos.OfType<JsonObject>())
        {
            if (repo["sessoes"] is not JsonArray lista) continue;
            var no = lista.OfType<JsonObject>().FirstOrDefault(s => string.Equals(Texto(s, "sessionId"), sessionId, StringComparison.OrdinalIgnoreCase));
            if (no is null) continue;
            lista.Remove(no);
            return no;
        }
        return null;
    }
}
