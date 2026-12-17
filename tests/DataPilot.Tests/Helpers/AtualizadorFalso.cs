using DataPilot.Wpf.Features.Atualizacao;

namespace DataPilot.Tests.Helpers;

public sealed class AtualizadorFalso : IAtualizador
{
    public TaskCompletionSource<VersaoNova?> Download { get; } = new();

    public int Reinicios { get; private set; }

    public Task<VersaoNova?> Baixar() => Download.Task;

    public void Reiniciar() => Reinicios++;
}
