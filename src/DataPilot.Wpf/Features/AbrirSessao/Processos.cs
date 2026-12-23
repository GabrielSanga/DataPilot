using System.ComponentModel;
using System.Diagnostics;

namespace DataPilot.Wpf.Features.AbrirSessao;

public sealed record ResultadoProcesso(int Codigo, string Saida, string Erro);

public interface IProcessos
{
    ResultadoProcesso Executar(string executavel, IReadOnlyList<string> argumentos, TimeSpan limite, IReadOnlyDictionary<string, string>? variaveis = null);
}

public sealed class Processos : IProcessos
{
    public ResultadoProcesso Executar(string executavel, IReadOnlyList<string> argumentos, TimeSpan limite, IReadOnlyDictionary<string, string>? variaveis = null)
    {
        using var processo = Process.Start(MontarInicio(executavel, argumentos, variaveis)) ?? throw new Win32Exception($"Não foi possível iniciar {executavel}.");

        // Lê as duas saídas enquanto o processo roda; com uma delas cheia, ele travaria
        var saida = processo.StandardOutput.ReadToEndAsync();
        var erro = processo.StandardError.ReadToEndAsync();

        if (!processo.WaitForExit(limite))
        {
            Encerrar(processo);
            throw new TimeoutException();
        }

        return new ResultadoProcesso(processo.ExitCode, saida.GetAwaiter().GetResult(), erro.GetAwaiter().GetResult());
    }

    private static ProcessStartInfo MontarInicio(string executavel, IReadOnlyList<string> argumentos, IReadOnlyDictionary<string, string>? variaveis)
    {
        // Roda sem janela e entrega as saídas ao painel
        var inicio = new ProcessStartInfo(executavel)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        foreach (var argumento in argumentos) inicio.ArgumentList.Add(argumento);

        // Somadas às variáveis que o processo já herda do painel
        if (variaveis is not null)
            foreach (var (nome, valor) in variaveis) inicio.Environment[nome] = valor;

        return inicio;
    }

    private static void Encerrar(Process processo)
    {
        try { processo.Kill(entireProcessTree: true); }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException) { } // já terminou
    }
}
