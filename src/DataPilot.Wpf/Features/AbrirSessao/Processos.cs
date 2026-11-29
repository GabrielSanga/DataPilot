using System.ComponentModel;
using System.Diagnostics;

namespace DataPilot.Wpf.Features.AbrirSessao;

public sealed record ResultadoProcesso(int Codigo, string Saida, string Erro);

public interface IProcessos
{
    ResultadoProcesso Executar(string executavel, IReadOnlyList<string> argumentos, TimeSpan limite);

    void Iniciar(string executavel, IReadOnlyList<string> argumentos);
}

public sealed class Processos : IProcessos
{
    public ResultadoProcesso Executar(string executavel, IReadOnlyList<string> argumentos, TimeSpan limite)
    {
        var info = Preparar(executavel, argumentos);
        info.CreateNoWindow = true;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        using var processo = Process.Start(info) ?? throw new Win32Exception($"Não foi possível iniciar {executavel}.");
        var saida = processo.StandardOutput.ReadToEndAsync();
        var erro = processo.StandardError.ReadToEndAsync();
        if (!processo.WaitForExit(limite))
        {
            try { processo.Kill(entireProcessTree: true); }
            catch (Exception e) when (e is Win32Exception or InvalidOperationException) { } // já terminou
            throw new TimeoutException();
        }
        return new ResultadoProcesso(processo.ExitCode, saida.GetAwaiter().GetResult(), erro.GetAwaiter().GetResult());
    }

    public void Iniciar(string executavel, IReadOnlyList<string> argumentos)
    {
        using var processo = Process.Start(Preparar(executavel, argumentos)) ?? throw new Win32Exception($"Não foi possível iniciar {executavel}.");
    }

    private static ProcessStartInfo Preparar(string executavel, IReadOnlyList<string> argumentos)
    {
        var info = new ProcessStartInfo(executavel) { UseShellExecute = false };
        foreach (var argumento in argumentos) info.ArgumentList.Add(argumento);
        return info;
    }
}
