using DataPilot.Core;

namespace DataPilot.Tests.Helpers;

public static class Fabrica
{
    public static readonly DateTimeOffset Agora = new(2026, 11, 14, 12, 0, 0, TimeSpan.Zero);

    public static Sessao Sessao(TimeSpan idade, string id = "s1", Agente agente = Agente.Claude, string cwd = "/workspace/App") => new(agente, id, cwd, Agora - idade);

    public static string Json(string id = "s1", string agente = "claude", string cwd = "/workspace/App", string extra = "") => $$"""{"agente":"{{agente}}","session_id":"{{id}}","cwd":"{{cwd}}"{{extra}}}""";
}
