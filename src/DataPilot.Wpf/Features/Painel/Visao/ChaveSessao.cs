using DataPilot.Core;

namespace DataPilot.Wpf.Features.Painel.Visao;

public static class ChaveSessao
{
    public static (Agente, string) De(Agente agente, string sessionId) => (agente, sessionId.ToLowerInvariant());
}
