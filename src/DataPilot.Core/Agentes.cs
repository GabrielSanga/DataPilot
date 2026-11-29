namespace DataPilot.Core;

public static class Agentes
{
    public static string NoArquivo(Agente agente) => agente == Agente.Claude ? "claude" : "codex";

    public static string Nome(Agente agente) => agente == Agente.Claude ? "Claude" : "Codex";

    public static bool TentarLer(string? texto, out Agente agente)
    {
        switch (texto)
        {
            case "claude": agente = Agente.Claude; return true;
            case "codex": agente = Agente.Codex; return true;
            default: agente = default; return false;
        }
    }
}
