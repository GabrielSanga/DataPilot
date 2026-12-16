namespace DataPilot.Core;

public static class ChaveSessao
{
    public static (Agente, string) De(Agente agente, string sessionId) => (agente, sessionId.ToLowerInvariant());
}
