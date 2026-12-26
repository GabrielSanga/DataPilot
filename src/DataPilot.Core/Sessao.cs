namespace DataPilot.Core;

public sealed record Sessao(Agente Agente, string SessionId, string Cwd, DateTimeOffset ArquivoCriadoEm, string? LancamentoId = null);
