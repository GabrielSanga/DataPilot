using DataPilot.Wpf.Features.AbrirSessao;

namespace DataPilot.Tests.Helpers;

public sealed class ProcessosFalso(params Func<ResultadoProcesso>[] respostas) : IProcessos
{
    private readonly Queue<Func<ResultadoProcesso>> _respostas = new(respostas);

    public List<(string Executavel, string Argumentos, TimeSpan Limite)> Chamadas { get; } = [];

    public List<IReadOnlyDictionary<string, string>?> Variaveis { get; } = [];

    public ResultadoProcesso Executar(string executavel, IReadOnlyList<string> argumentos, TimeSpan limite, IReadOnlyDictionary<string, string>? variaveis = null)
    {
        Chamadas.Add((executavel, string.Join(' ', argumentos), limite));
        Variaveis.Add(variaveis);
        return _respostas.Count > 0 ? _respostas.Dequeue()() : new ResultadoProcesso(0, "true\n", "");
    }
}
