using DataPilot.Core;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Features.Ambiente;

namespace DataPilot.Tests.Features.Ambiente;

public sealed class PreparadorDoAmbienteTests : IDisposable
{
    private readonly PastaTemporaria _pasta = new();
    private readonly PastaDoAmbiente _ambiente;

    public PreparadorDoAmbienteTests() => _ambiente = new PastaDoAmbiente($@"{_pasta.Caminho}\ambiente");

    public void Dispose() => _pasta.Dispose();

    private PreparadorDoAmbiente Novo(ProcessosFalso processos) => new(processos, _ambiente, "1.2.3", @"D:\Fontes");

    private static ResultadoProcesso Certo() => new(0, "", "");

    [Fact]
    public void Sobe_as_imagens_da_versao_instalada_sem_construir()
    {
        var processos = new ProcessosFalso(Certo);
        Assert.True(Novo(processos).Subir().Ok);

        var (executavel, argumentos, limite) = Assert.Single(processos.Chamadas);
        Assert.Equal("docker", executavel);
        Assert.Equal($"compose -f {PreparadorDoAmbiente.ArquivoCompose} --progress quiet up --detach --no-build --pull missing --remove-orphans", argumentos);
        Assert.Equal(PreparadorDoAmbiente.Limite, limite);
        var variaveis = Assert.Single(processos.Variaveis)!;
        Assert.Equal("1.2.3", variaveis["DATAPILOT_VERSAO"]);
        Assert.Equal(_ambiente.Caminho, variaveis["PASTA_AMBIENTE"]);
        Assert.Equal(@"D:\Fontes", variaveis["RAIZ_FONTES"]);
        Assert.Equal("", variaveis["TFS_URL"]);
    }

    [Fact]
    public void Acesso_ao_TFS_vai_para_o_compose_sem_a_senha()
    {
        new AcessoTfs(_ambiente).Salvar(new ConfiguracaoTfs("http://servidor:8080/tfs", "Projects", @"DOMINIO\ia"), "s3nh@");
        var processos = new ProcessosFalso(Certo);
        Novo(processos).Subir();

        var variaveis = Assert.Single(processos.Variaveis)!;
        Assert.Equal(("http://servidor:8080/tfs", "Projects", @"DOMINIO\ia"), (variaveis["TFS_URL"], variaveis["TFS_COLECAO"], variaveis["TFS_USUARIO"]));
        Assert.DoesNotContain("s3nh@", variaveis.Values);
    }

    [Fact]
    public void Aplicar_sobe_rele_a_regra_do_proxy_e_reinicia_o_MCP()
    {
        var processos = new ProcessosFalso();
        Assert.True(Novo(processos).AplicarConfiguracoes().Ok);
        Assert.StartsWith("compose ", processos.Chamadas[0].Argumentos);
        Assert.Equal(["exec datapilot-proxy squid -k reconfigure", "restart datapilot-mcp-tfs"], processos.Chamadas.Skip(1).Select(c => c.Argumentos));
    }

    [Fact]
    public void Proxy_que_ainda_nao_rele_a_regra_e_reiniciado()
    {
        var processos = new ProcessosFalso(Certo, () => new ResultadoProcesso(1, "", "no running copy"));
        Assert.True(Novo(processos).AplicarConfiguracoes().Ok);
        Assert.Equal(["restart datapilot-proxy", "restart datapilot-mcp-tfs"], processos.Chamadas.Skip(2).Select(c => c.Argumentos));
    }

    [Fact]
    public void Falha_do_compose_mostra_o_erro_e_nao_segue()
    {
        var processos = new ProcessosFalso(() => new ResultadoProcesso(1, "", "No such image: datapilot-agente:1.2.3\n"));
        var resultado = Novo(processos).AplicarConfiguracoes();
        Assert.Contains("versão 1.2.3", resultado.Erro);
        Assert.Contains("No such image: datapilot-agente:1.2.3", resultado.Erro);
        Assert.Single(processos.Chamadas);
    }

    [Fact]
    public void Docker_que_nao_responde_vira_aviso()
    {
        var processos = new ProcessosFalso(() => throw new TimeoutException());
        Assert.Contains("demorou demais", Novo(processos).Subir().Erro);
    }
}
