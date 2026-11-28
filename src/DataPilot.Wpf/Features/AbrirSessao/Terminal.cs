using System.ComponentModel;
using System.IO;
using DataPilot.Core.Display;
using DataPilot.Core.Models;
using DataPilot.Core.Sessions;

namespace DataPilot.Wpf.Features.AbrirSessao;

/// <summary>
/// Abre o terminal do comando. Antes, confere se o Docker responde e se o container existe, e o inicia se estiver
/// parado: sem isso a aba abriria só para mostrar o erro, e o registro ficaria para trás.
/// </summary>
public sealed class Terminal(IProcessos processos)
{
    public static readonly TimeSpan LimiteVerificacao = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan LimiteInicio = TimeSpan.FromSeconds(20);

    private const string SemResposta = "O Docker não respondeu. Abra o Docker Desktop, espere ele iniciar e tente de novo.";
    private const string Alternativa = "Suba o ambiente com \"docker compose up -d\" na pasta docker.";

    public Resultado Abrir(ComandoTerminal comando)
    {
        var preparado = PrepararContainer(comando.Container);
        if (!preparado.Ok) return preparado;
        try
        {
            processos.Iniciar(comando.Executavel, comando.Argumentos);
            return Resultado.Sucesso;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or PlatformNotSupportedException)
        {
            return Resultado.Falha(
                $"Não foi possível iniciar {comando.Executavel}. O Windows Terminal está instalado? ({e.Message})");
        }
    }

    private Resultado PrepararContainer(string container)
    {
        try
        {
            // "--type container": a imagem tem o mesmo nome do container padrão e não pode ser confundida com ele.
            var estado = Docker(LimiteVerificacao, "inspect", "--type", "container", "--format", "{{.State.Running}}", container);
            if (estado.Codigo != 0)
            {
                // "No such object" ou "No such container", conforme a versão do Docker.
                var inexistente = estado.Erro.Contains("no such object", StringComparison.OrdinalIgnoreCase)
                    || estado.Erro.Contains("no such container", StringComparison.OrdinalIgnoreCase);
                return Resultado.Falha(inexistente ? $"O container {container} não existe. {Alternativa}" : SemResposta);
            }
            if (estado.Saida.Trim() == "true") return Resultado.Sucesso;

            var inicio = Docker(LimiteInicio, "start", container);
            return inicio.Codigo == 0
                ? Resultado.Sucesso
                : Resultado.Falha(
                    $"Não foi possível iniciar o container {container} ({TextoExibicao.Limpar(inicio.Erro.Trim())}). {Alternativa}");
        }
        catch (TimeoutException)
        {
            return Resultado.Falha(SemResposta);
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or IOException)
        {
            return Resultado.Falha(
                $"Não foi possível executar o docker. O Docker Desktop está instalado? Instale-o e tente de novo. ({e.Message})");
        }
    }

    private ResultadoProcesso Docker(TimeSpan limite, params string[] argumentos)
        => processos.Executar(Constantes.ExecutavelDocker, argumentos, limite);
}
