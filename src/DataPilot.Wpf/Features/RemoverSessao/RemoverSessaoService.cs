using System.Globalization;
using System.Text.Json.Nodes;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using static DataPilot.Wpf.Compartilhado.ArquivoDeDados.Edicao;

namespace DataPilot.Wpf.Features.RemoverSessao;

public sealed class RemoverSessaoService(ArquivoDeDados arquivo)
{
    /// <summary>
    /// Exclui a sessão do painel numa única gravação: remove o registro, se houver, e acrescenta o agente, o
    /// identificador e a data à lista <c>excluidas</c>. Nada do agente nem da pasta de status é tocado. Excluir de novo
    /// uma sessão já excluída não duplica o item.
    /// </summary>
    public Resultado Excluir(Agente agente, string sessionId, DateTimeOffset excluidaEm)
    {
        // O agente vem de um tipo já lido; fora do enum é bug, e gravá-lo viraria "codex" no arquivo.
        if (!Enum.IsDefined(agente)) throw new ArgumentException("Agente inválido.");
        if (!ValidadorEntrada.IdentificadorExclusaoValido(sessionId)) return Resultado.Falha("Identificador de sessão inválido.");

        using var edicao = arquivo.Editar();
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

    /// <summary>
    /// Cancela o lançamento pendente. Se ele não existe mais, porque o vínculo automático o consumiu entre a tela e o
    /// clique, não há o que fazer e nada é gravado.
    /// </summary>
    public Resultado CancelarLancamento(string lancamentoId)
    {
        using var edicao = arquivo.Editar();
        if (!edicao.Ok) return Resultado.Falha(edicao.Erro);

        return edicao.RetirarLancamento(lancamentoId) ? edicao.Gravar() : Resultado.Sucesso;
    }
}
