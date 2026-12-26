namespace DataPilot.Core;

public enum Agente { Claude, Codex }

public sealed record Sessao(Agente Agente, string SessionId, string Cwd, DateTimeOffset ArquivoCriadoEm, string? LancamentoId = null);
