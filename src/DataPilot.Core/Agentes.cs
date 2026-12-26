namespace DataPilot.Core;

public enum Agente { Claude, Codex }

/// <summary>AceitaId: a sessão nova usa o identificador criado pelo painel. Sem isso, ela nasce de um lançamento pendente.</summary>
public sealed record FichaAgente(string NoArquivo, string Nome, bool AceitaId);

/// <summary>Único lugar que diferencia os agentes. A cor de cada um é "Agente" + Nome, em Cores.xaml e CoresAltoContraste.xaml.</summary>
public static class Agentes
{
    private static readonly Dictionary<Agente, FichaAgente> Fichas = new()
    {
        [Agente.Claude] = new("claude", "Claude", AceitaId: true),
        [Agente.Codex] = new("codex", "Codex", AceitaId: false),
    };

    public static IReadOnlyCollection<Agente> Todos => Fichas.Keys;

    public static string NoArquivo(Agente agente) => Fichas[agente].NoArquivo;

    public static string Nome(Agente agente) => Fichas[agente].Nome;

    public static bool AceitaId(Agente agente) => Fichas[agente].AceitaId;

    public static bool TentarLer(string? texto, out Agente agente)
    {
        foreach (var (chave, ficha) in Fichas)
        {
            if (ficha.NoArquivo != texto) continue;
            agente = chave;
            return true;
        }
        agente = default;
        return false;
    }
}
