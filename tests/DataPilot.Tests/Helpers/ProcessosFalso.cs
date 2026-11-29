using System.ComponentModel;
using DataPilot.Wpf.Features.AbrirSessao;

namespace DataPilot.Tests.Helpers;

public sealed record Iniciado(string Executavel, IReadOnlyList<string> Argumentos)
{
    public string Container => Argumentos[Argumentos.ToList().IndexOf("--tty") + 1];
}

public sealed class ProcessosFalso(params Func<ResultadoProcesso>[] respostas) : IProcessos
{
    private readonly Queue<Func<ResultadoProcesso>> _respostas = new(respostas);

    public List<(string Executavel, string Argumentos, TimeSpan Limite)> Chamadas { get; } = [];
    public List<Iniciado> Comandos { get; } = [];
    public bool Falhar { get; set; }
    public Action? AoIniciar { get; init; }

    public ResultadoProcesso Executar(string executavel, IReadOnlyList<string> argumentos, TimeSpan limite)
    {
        Chamadas.Add((executavel, string.Join(' ', argumentos), limite));
        return _respostas.Count > 0 ? _respostas.Dequeue()() : new ResultadoProcesso(0, "true\n", "");
    }

    public void Iniciar(string executavel, IReadOnlyList<string> argumentos)
    {
        if (Falhar) throw new Win32Exception("wt.exe ausente");
        AoIniciar?.Invoke();
        Comandos.Add(new Iniciado(executavel, argumentos));
    }
}
