using System.ComponentModel;
using DataPilot.Wpf.Features.AbrirSessao;

namespace DataPilot.Tests.Helpers;

/// <summary>Um processo que o painel mandou iniciar.</summary>
public sealed record Iniciado(string Executavel, IReadOnlyList<string> Argumentos)
{
    /// <summary>O container do <c>docker exec</c> deste comando.</summary>
    public string Container => Argumentos[Argumentos.ToList().IndexOf("--tty") + 1];
}

/// <summary>
/// Nenhum processo de verdade: <see cref="Executar"/> devolve as respostas roteirizadas (sem roteiro, o container está
/// em execução) e <see cref="Iniciar"/> só registra a chamada.
/// </summary>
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
