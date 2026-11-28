using System.Text.Json.Nodes;
using DataPilot.Core.Display;
using DataPilot.Core.Linking;
using DataPilot.Core.Models;
using DataPilot.Core.Validation;
using DataPilot.Wpf.Compartilhado;
using static DataPilot.Wpf.Compartilhado.ArquivoDeDados.Edicao;

namespace DataPilot.Wpf.Features.VincularSessao;

/// <summary>Trabalho oferecido no diálogo de vínculo, com os repositórios dele e o que coincide com a pasta da sessão (se houver).</summary>
public sealed record OpcaoDemandaVinculo(string Id, string Texto, IReadOnlyList<string> Repositorios, string? RepositorioSugerido);

public sealed class VincularSessaoService(ArquivoDeDados arquivo)
{
    /// <summary>Os trabalhos que podem receber a sessão: nem arquivados nem "Sessões".</summary>
    public IReadOnlyList<OpcaoDemandaVinculo> Opcoes(string pastaDeTrabalho)
        => arquivo.Carregar().Demandas
            .Where(d => !d.Arquivada && !RegrasDemanda.EhImplicita(d.Id))
            .Select(d => new OpcaoDemandaVinculo(
                d.Id,
                TextoExibicao.Limpar(d.Titulo),
                d.Repositorios.Select(r => r.Pasta).ToList(),
                d.Repositorios.Select(r => r.Pasta).FirstOrDefault(p => RegrasVinculo.PastaCoincide(pastaDeTrabalho, p))))
            .ToList();

    /// <summary>
    /// Vínculo explícito de uma sessão que o painel não abriu. Recebe só o <see cref="PedidoVinculo"/> (agente e
    /// identificador); demanda, pasta e rótulo vêm da escolha do usuário. Grava <c>vinculadaEm</c> (e usa a mesma
    /// data em <c>criadaEm</c>) e vincula o repositório à demanda quando faltar. Demanda arquivada não recebe vínculo.
    /// Uma sessão já registrada em "Sessões" (<c>sem-demanda</c>) é movida para a demanda escolhida, com o repositório
    /// e o rótulo escolhidos (sem rótulo escolhido, mantém o que tinha).
    /// </summary>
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

    /// <summary>Tira o nó da sessão da demanda e o devolve inteiro, para preservar campos desconhecidos; nulo se ela não está ali.</summary>
    private static JsonObject? Retirar(JsonObject demanda, string sessionId)
    {
        if (demanda["repositorios"] is not JsonArray repos) return null;
        foreach (var repo in repos.OfType<JsonObject>())
        {
            if (repo["sessoes"] is not JsonArray lista) continue;
            var no = lista.OfType<JsonObject>().FirstOrDefault(
                s => string.Equals(Texto(s, "sessionId"), sessionId, StringComparison.OrdinalIgnoreCase));
            if (no is null) continue;
            lista.Remove(no);
            return no;
        }
        return null;
    }
}
