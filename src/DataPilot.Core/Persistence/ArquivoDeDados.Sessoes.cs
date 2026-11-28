using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json;
using System.Text;
using DataPilot.Core.Linking;
using DataPilot.Core.Models;
using DataPilot.Core.Validation;
using static DataPilot.Core.Persistence.ArquivoDeDados.Edicao;

namespace DataPilot.Core.Persistence;

public sealed partial class ArquivoDeDados
{
    /// <summary>
    /// Exclui a sessão do painel numa única gravação: remove o registro, se houver, e acrescenta o agente, o
    /// identificador e a data à lista <c>excluidas</c>. Nada do agente nem da pasta de status é tocado. Excluir de novo
    /// uma sessão já excluída não duplica o item.
    /// </summary>
    public Resultado ExcluirSessao(Agente agente, string sessionId, DateTimeOffset excluidaEm)
    {
        if (!Enum.IsDefined(agente)) return Resultado.Falha("Agente inválido.");
        if (!ValidadorEntrada.IdentificadorExclusaoValido(sessionId)) return Resultado.Falha("Identificador de sessão inválido.");

        using var edicao = Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        edicao.RetirarSessoes(sessionId);

        if (edicao.Raiz["excluidas"] is not JsonArray lista) edicao.Raiz["excluidas"] = lista = new JsonArray();
        var jaExcluida = lista.OfType<JsonObject>().Any(e =>
            string.Equals(Texto(e, "sessionId"), sessionId, StringComparison.OrdinalIgnoreCase)
            && Texto(e, "agente") == Agentes.NoArquivo(agente));
        if (!jaExcluida)
            lista.Add(new JsonObject
            {
                ["agente"] = Agentes.NoArquivo(agente),
                ["sessionId"] = sessionId,
                ["excluidaEm"] = excluidaEm.ToString("o", CultureInfo.InvariantCulture),
            });
        return edicao.Gravar();
    }

    private static List<SessaoExcluida> ExtrairExcluidas(JsonObject raiz)
    {
        var resultado = new List<SessaoExcluida>();
        if (raiz["excluidas"] is not JsonArray lista) return resultado;
        foreach (var e in lista.OfType<JsonObject>())
        {
            if (!Agentes.TentarLer(Texto(e, "agente"), out var agente)) continue;
            var id = Texto(e, "sessionId");
            if (!ValidadorEntrada.IdentificadorExclusaoValido(id)) continue;
            var data = DateTimeOffset.TryParse(Texto(e, "excluidaEm"), CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var d) ? d : DateTimeOffset.MinValue;
            resultado.Add(new SessaoExcluida(agente, id!, data));
        }
        return resultado;
    }
}
