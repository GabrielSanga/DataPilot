using DataPilot.Wpf.Features.AbrirSessao;

namespace DataPilot.Tests.Helpers;

public sealed class AbasDeTerminalFalso : IAbasDeTerminal
{
    public List<ComandoTerminal> Comandos { get; } = [];
    public bool Falhar { get; set; }
    public Action? AoAbrir { get; init; }

    public void Abrir(ComandoTerminal comando)
    {
        if (Falhar) throw new InvalidOperationException("terminal recusado");
        AoAbrir?.Invoke();
        Comandos.Add(comando);
    }
}
