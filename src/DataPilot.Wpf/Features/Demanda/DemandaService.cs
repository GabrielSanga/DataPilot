using System.Globalization;
using System.Text.Json.Nodes;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using static DataPilot.Wpf.Compartilhado.ArquivoDeDados.Edicao;

namespace DataPilot.Wpf.Features.Demanda;

public sealed class DemandaService(ArquivoDeDados arquivo)
{
    /// <summary>Cria o trabalho só com o título e devolve o identificador gerado.</summary>
    public Resultado<string> Criar(string titulo, DateTimeOffset criadaEm, Func<Guid>? gerarGuid = null)
    {
        if (!ValidadorEntrada.TituloValido(titulo)) return Resultado<string>.Falha(ValidadorEntrada.MensagemTitulo);
        var guid = gerarGuid ?? Guid.NewGuid;

        using var edicao = arquivo.Editar();
        if (!edicao.Ok) return Resultado<string>.Falha(edicao.Erro);

        var demandas = edicao.Raiz["demandas"]!.AsArray();
        var existentes = demandas.OfType<JsonObject>()
            .Select(d => Texto(d, "id")).OfType<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        existentes.Add(RegrasDemanda.IdDemandaImplicita);

        string? id = null;
        for (var tentativa = 0; tentativa < 100 && id is null; tentativa++)
        {
            var candidato = "t" + guid().ToString("N")[..8];
            if (!existentes.Contains(candidato)) id = candidato;
        }
        if (id is null) return Resultado<string>.Falha("Não foi possível gerar um identificador para o trabalho.");

        var nova = new JsonObject { ["id"] = id, ["titulo"] = titulo };
        nova["criadaEm"] = criadaEm.ToString("o", CultureInfo.InvariantCulture);
        nova["arquivada"] = false;
        nova["repositorios"] = new JsonArray();
        demandas.Add(nova);

        var gravou = edicao.Gravar();
        return gravou.Ok ? Resultado<string>.Sucesso(id) : Resultado<string>.Falha(gravou.Erro);
    }

    public Resultado Editar(string id, string titulo)
    {
        if (RegrasDemanda.EhImplicita(id)) return Resultado.Falha("\"Sessões\" não pode ser editada.");
        if (!ValidadorEntrada.TituloValido(titulo)) return Resultado.Falha(ValidadorEntrada.MensagemTitulo);

        using var edicao = arquivo.Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        var demanda = edicao.Demanda(id);
        if (demanda is null) return Resultado.Falha($"O trabalho {id} não existe.");
        demanda["titulo"] = titulo;
        return edicao.Gravar();
    }

    public Resultado Arquivar(string id)
        => RegrasDemanda.EhImplicita(id)
            ? Resultado.Falha("\"Sessões\" não pode ser arquivada.")
            : DefinirArquivada(id, true);

    public Resultado Desarquivar(string id) => DefinirArquivada(id, false);

    /// <summary>
    /// Apaga o trabalho do arquivo de dados, com os repositórios, as sessões registradas e os lançamentos dele. As
    /// conversas dos agentes não são tocadas. A confirmação é de quem chama.
    /// </summary>
    public Resultado Deletar(string id)
    {
        if (RegrasDemanda.EhImplicita(id)) return Resultado.Falha("\"Sessões\" não pode ser deletada.");

        using var edicao = arquivo.Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        var demandas = edicao.Raiz["demandas"]!.AsArray();
        var removido = false;
        // Um id repetido no arquivo (editado à mão) também sai, para o trabalho não voltar na próxima leitura.
        while (edicao.Demanda(id) is { } demanda)
            removido = demandas.Remove(demanda);
        return removido ? edicao.Gravar() : Resultado.Falha($"O trabalho {id} não existe.");
    }

    private Resultado DefinirArquivada(string id, bool arquivada)
    {
        using var edicao = arquivo.Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        var demanda = edicao.Demanda(id);
        if (demanda is null) return Resultado.Falha($"O trabalho {id} não existe.");
        if (arquivada && EstaArquivada(demanda)) return Resultado.Falha("O trabalho já está arquivado.");
        demanda["arquivada"] = arquivada;
        return edicao.Gravar();
    }
}
