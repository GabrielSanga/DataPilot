using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Features.Ambiente;

namespace DataPilot.Tests.Features.Ambiente;

public class PreparadorDoAmbienteTests
{
    [Fact]
    public void Sobe_as_imagens_da_versao_instalada_sem_construir()
    {
        var processos = new ProcessosFalso(() => new ResultadoProcesso(0, "", ""));
        Assert.True(new PreparadorDoAmbiente(processos, "1.2.3", @"D:\Fontes").Subir().Ok);

        var (executavel, argumentos, limite) = Assert.Single(processos.Chamadas);
        Assert.Equal("docker", executavel);
        Assert.StartsWith($"compose -f {PreparadorDoAmbiente.ArquivoCompose} --progress quiet", argumentos);
        Assert.EndsWith("up --detach --no-build --pull missing --remove-orphans", argumentos);
        Assert.Equal(PreparadorDoAmbiente.Limite, limite);
        var variaveis = Assert.Single(processos.Variaveis)!;
        Assert.Equal("1.2.3", variaveis["DATAPILOT_VERSAO"]);
        Assert.Equal(PreparadorDoAmbiente.Pasta, variaveis["PASTA_AMBIENTE"]);
        Assert.Equal(@"D:\Fontes", variaveis["RAIZ_FONTES"]);
    }

    [Fact]
    public void Falha_do_compose_mostra_o_erro()
    {
        var processos = new ProcessosFalso(() => new ResultadoProcesso(1, "", "No such image: datapilot-agente:1.2.3\n"));
        var resultado = new PreparadorDoAmbiente(processos, "1.2.3", @"C:\Fontes").Subir();
        Assert.Contains("versão 1.2.3", resultado.Erro);
        Assert.Contains("No such image: datapilot-agente:1.2.3", resultado.Erro);
    }

    [Fact]
    public void Docker_que_nao_responde_vira_aviso()
    {
        var processos = new ProcessosFalso(() => throw new TimeoutException());
        Assert.Contains("demorou demais", new PreparadorDoAmbiente(processos, "1.2.3", @"C:\Fontes").Subir().Erro);
    }
}
