using System.Globalization;
using System.Text.Json.Nodes;
using DataPilot.Core.Models;
using DataPilot.Core.Persistence;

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
}
