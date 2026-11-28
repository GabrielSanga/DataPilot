using DataPilot.Core.Models;

namespace DataPilot.Wpf.Features.Painel.Visao;

/// <summary>Chave que identifica uma sessão: o agente e o id sem diferença de maiúsculas.</summary>
public static class ChaveSessao
{
    public static (Agente, string) De(Agente agente, string sessionId) => (agente, sessionId.ToLowerInvariant());
}
