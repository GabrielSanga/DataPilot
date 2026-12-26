using System.ComponentModel;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Features.AbrirSessao;

namespace DataPilot.Tests.Features.AbrirSessao;

public class ContainerDoAgenteTests
{
    private static ResultadoProcesso Ok(string saida = "") => new(0, saida, "");
    private static ResultadoProcesso Erro(string erro) => new(1, "", erro);

    private static string Falha(ProcessosFalso processos)
    {
        var r = new ContainerDoAgente(processos).Preparar();
        Assert.False(r.Ok);
        return r.Erro!;
    }

    [Fact]
    public void Container_em_execucao_nao_e_iniciado_de_novo()
    {
        var processos = new ProcessosFalso(() => Ok("true\n"));
        Assert.True(new ContainerDoAgente(processos).Preparar().Ok);
        Assert.Equal(("docker", "inspect --type container --format {{.State.Running}} datapilot-agente", TimeSpan.FromSeconds(10)), Assert.Single(processos.Chamadas));
    }

    [Fact]
    public void Container_parado_e_iniciado()
    {
        var processos = new ProcessosFalso(() => Ok("false\n"), () => Ok());
        Assert.True(new ContainerDoAgente(processos).Preparar().Ok);
        Assert.Equal(("docker", "start datapilot-agente", TimeSpan.FromSeconds(20)), processos.Chamadas[1]);
    }

    [Fact]
    public void Container_que_nao_inicia() => Assert.Contains("Não foi possível iniciar o container", Falha(new(() => Ok("false"), () => Erro("porta em uso"))));

    [Theory]
    [InlineData("Error response from daemon: No such container: datapilot-agente")]
    [InlineData("Error: No such object: datapilot-agente")]
    public void Container_inexistente_orienta_a_subir_o_ambiente(string erro)
    {
        var mensagem = Falha(new(() => Erro(erro)));
        Assert.Contains("docker compose up -d", mensagem);
        Assert.DoesNotContain("Windows", mensagem);
    }

    [Fact]
    public void Docker_parado_orienta_a_abrir_o_docker_desktop() => Assert.Contains("Abra o Docker Desktop", Falha(new(() => Erro("failed to connect to the docker API"))));

    [Fact]
    public void Tempo_limite_orienta_a_abrir_o_docker_desktop()
    {
        Assert.Contains("Abra o Docker Desktop", Falha(new(() => throw new TimeoutException())));
        Assert.Contains("Abra o Docker Desktop", Falha(new(() => Ok("false"), () => throw new TimeoutException())));
    }

    [Fact]
    public void Docker_ausente()
    {
        var mensagem = Falha(new(() => throw new Win32Exception(2)));
        Assert.Contains("Não foi possível executar o docker", mensagem);
        Assert.DoesNotContain("Windows", mensagem);
    }

    [Fact]
    public void Processo_real_devolve_saida_e_respeita_o_limite()
    {
        var processos = new Processos();
        var r = processos.Executar("cmd.exe", ["/c", "echo", "ok"], TimeSpan.FromSeconds(30));
        Assert.Equal((0, "ok"), (r.Codigo, r.Saida.Trim()));
        Assert.Throws<TimeoutException>(() => processos.Executar("ping.exe", ["-n", "20", "127.0.0.1"], TimeSpan.FromMilliseconds(300)));
        Assert.Throws<Win32Exception>(() => processos.Executar("nao-existe-datapilot.exe", [], TimeSpan.FromSeconds(1)));
    }
}
