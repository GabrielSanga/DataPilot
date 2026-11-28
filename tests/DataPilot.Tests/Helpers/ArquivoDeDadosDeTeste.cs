using System.Globalization;
using System.Text.Json.Nodes;
using DataPilot.Core.Models;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Tests.Helpers;

public static class ArquivoDeDadosDeTeste
{
    /// <summary>Cria um trabalho com identificador escolhido, para montar cenários (o painel gera o identificador).</summary>
    public static Resultado CriarDemanda(this ArquivoDeDados dados, string id, string titulo, string? change, DateTimeOffset criadaEm)
    {
        using var edicao = dados.Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        edicao.Raiz["demandas"]!.AsArray().Add(new JsonObject
        {
            ["id"] = id,
            ["titulo"] = titulo,
            ["criadaEm"] = criadaEm.ToString("o", CultureInfo.InvariantCulture),
            ["arquivada"] = false,
            ["repositorios"] = new JsonArray(),
        });
        return edicao.Gravar();
    }

    /// <summary>Grava uma sessão num repositório já vinculado (ou em "Sessões"), para montar cenários.</summary>
    public static Resultado RegistrarSessao(this ArquivoDeDados dados, string demandaId, string pasta, Agente agente,
        string sessionId, string? rotulo, DateTimeOffset criadaEm)
        => dados.NoRepositorio(demandaId, pasta, repo =>
            ArquivoDeDados.Edicao.AdicionarSessao(repo, agente, sessionId, rotulo, criadaEm, vinculadaEm: null));

    /// <summary>Grava um lançamento pendente num repositório já vinculado, para montar cenários.</summary>
    public static Resultado RegistrarLancamento(this ArquivoDeDados dados, string demandaId, string pasta, Agente agente,
        string lancamentoId, string? rotulo, DateTimeOffset criadoEm)
        => dados.NoRepositorio(demandaId, pasta, repo =>
        {
            if (repo["lancamentos"] is not JsonArray lista) repo["lancamentos"] = lista = new JsonArray();
            var novo = new JsonObject
            {
                ["id"] = lancamentoId,
                ["agente"] = Agentes.NoArquivo(agente),
                ["execucao"] = ArquivoDeDados.Edicao.ExecucaoContainer,
            };
            if (rotulo is not null) novo["rotulo"] = rotulo;
            novo["criadoEm"] = criadoEm.ToString("o", CultureInfo.InvariantCulture);
            lista.Add(novo);
        });

    /// <summary>Tira o registro de uma sessão, para montar cenários.</summary>
    public static Resultado RetirarSessao(this ArquivoDeDados dados, string sessionId)
    {
        using var edicao = dados.Editar();
        return edicao.Ok && edicao.RetirarSessoes(sessionId) ? edicao.Gravar() : Resultado.Falha("Cenário sem a sessão.");
    }

    private static Resultado NoRepositorio(this ArquivoDeDados dados, string demandaId, string pasta, Action<JsonObject> mudanca)
    {
        using var edicao = dados.Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        var demanda = edicao.Demanda(demandaId);
        var repo = demanda is null ? null : ArquivoDeDados.Edicao.Repositorio(demanda, pasta);
        if (repo is null) return Resultado.Falha("Cenário sem o repositório.");
        mudanca(repo);
        return edicao.Gravar();
    }
}
