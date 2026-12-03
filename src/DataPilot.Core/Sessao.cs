namespace DataPilot.Core;

#region "Enums"

    public enum Agente
    {
        Claude,
        Codex
    }

#endregion

public sealed record Sessao(Agente Agente, string SessionId, string Cwd, DateTimeOffset ArquivoCriadoEm);
