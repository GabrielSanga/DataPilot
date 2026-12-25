using System.ComponentModel;
using System.IO;
using DataPilot.Core;

namespace DataPilot.Wpf.Features.AbrirSessao;

public sealed class Terminal(IProcessos processos, ITerminais terminais)
{
    public static readonly TimeSpan LimiteVerificacao = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan LimiteInicio = TimeSpan.FromSeconds(20);

    private const string SemResposta = "O Docker não respondeu. Abra o Docker Desktop, espere ele iniciar e tente de novo.";
    private const string Alternativa = "Reabra o painel, que prepara o ambiente ao abrir (sem o instalador, rode \"docker compose up -d\" na pasta docker).";

    public Resultado Abrir(ComandoTerminal comando)
    {
        var preparado = PrepararContainer(comando.Container);
        if (!preparado.Ok) return preparado;

        try
        {
            terminais.Abrir(comando);
            return Resultado.Sucesso;
        }
        catch (Exception e) // qualquer falha aqui precisa voltar ao serviço, que desfaz o registro
        {
            return Resultado.Falha($"Não foi possível abrir o terminal no painel. ({e.Message})");
        }
    }

    private Resultado PrepararContainer(string container)
    {
        try
        {
            var consulta = ConsultarExecucao(container);
            if (consulta.Codigo != 0) return Resultado.Falha(ContainerInexistente(consulta) ? $"O container {container} não existe. {Alternativa}" : SemResposta);

            var emExecucao = consulta.Saida.Trim() == "true";
            return emExecucao ? Resultado.Sucesso : Iniciar(container);
        }
        catch (TimeoutException)
        {
            return Resultado.Falha(SemResposta);
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or IOException)
        {
            return Resultado.Falha($"Não foi possível executar o docker. O Docker Desktop está instalado? Instale-o e tente de novo. ({e.Message})");
        }
    }

    // Sem "--type container", o inspect também procura imagens, redes e volumes com esse nome.
    private ResultadoProcesso ConsultarExecucao(string container) => Docker(LimiteVerificacao, "inspect", "--type", "container", "--format", "{{.State.Running}}", container);

    // O texto muda conforme a versão do Docker.
    private static bool ContainerInexistente(ResultadoProcesso consulta) => consulta.Erro.Contains("no such object", StringComparison.OrdinalIgnoreCase) || consulta.Erro.Contains("no such container", StringComparison.OrdinalIgnoreCase);

    private Resultado Iniciar(string container)
    {
        var inicio = Docker(LimiteInicio, "start", container);
        if (inicio.Codigo == 0) return Resultado.Sucesso;

        var erroDocker = TextoExibicao.Limpar(inicio.Erro.Trim());
        return Resultado.Falha($"Não foi possível iniciar o container {container} ({erroDocker}). {Alternativa}");
    }

    private ResultadoProcesso Docker(TimeSpan limite, params string[] argumentos) => processos.Executar(ComandoTerminal.ExecutavelDocker, argumentos, limite);
}
