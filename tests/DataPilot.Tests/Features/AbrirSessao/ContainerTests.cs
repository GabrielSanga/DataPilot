using System.Text;
using System.Text.Json.Nodes;
using DataPilot.Core;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Features.Repositorio;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Tests.Features.AbrirSessao;

public class ComandoTerminalContainerTests
{
    private const string Id = "0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c10";

    private static ComandoTerminal Novo(string pasta, Agente agente = Agente.Claude) => ComandoTerminal.Novo("CHG-142", "Ajuste", new RepositorioCadastrado(pasta, []), agente, agente == Agente.Claude ? Id : null, null);

    private static SessaoRegistrada Registrada() => new(Agente.Claude, Id, "Faturamento", null, Fabrica.Agora, "CHG-142", "Ajuste");

    private static string Caminho(ComandoTerminal c) => Encoding.UTF8.GetString(Convert.FromBase64String(c.Argumentos[c.Argumentos.ToList().IndexOf("--caminho") + 1]));

    [Fact]
    public void Claude_novo_no_container()
    {
        var c = Novo("Faturamento");
        Assert.Equal("docker", c.Executavel);
        Assert.Equal(Id, c.SessaoId);
        Assert.Equal(["exec", "--interactive", "--tty", "datapilot-agente",
            "/opt/painel/abrir.sh", "--agente", "claude", "--repo", "Faturamento", "--sessao", Id, "--modo", "novo"], c.Argumentos);
        Assert.Equal($"docker exec --interactive --tty datapilot-agente /opt/painel/abrir.sh --agente claude --repo Faturamento --sessao {Id} --modo novo", c.LinhaDeComando);
    }

    [Fact]
    public void Codex_novo_no_container_nao_leva_sessao()
    {
        var c = Novo("Faturamento", Agente.Codex);
        Assert.Equal(["--agente", "codex", "--repo", "Faturamento", "--modo", "novo"], c.Argumentos.TakeLast(6));
        Assert.DoesNotContain("--sessao", c.Argumentos);
    }

    [Fact]
    public void Retomada_do_claude_no_container() => Assert.Equal(["--agente", "claude", "--repo", "Faturamento", "--sessao", Id, "--modo", "retomar"], ComandoTerminal.Retomar(Registrada()).Argumentos.TakeLast(8));

    [Theory]
    [InlineData(@"C:\Fontes", "/workspace")]
    [InlineData(@"C:\Fontes\Grupo\Faturamento", "/workspace/Grupo/Faturamento")]
    [InlineData(@"c:\fontes\Meu Projeto;x", "/workspace/Meu Projeto;x")]
    [InlineData(@"C:\openspec\ERP", "/openspec/ERP")]
    [InlineData(@"C:\openspec\erp\Faturamento", "/openspec/ERP/Faturamento")]
    public void Pasta_dos_locais_vai_como_caminho_do_container(string pasta, string esperado)
    {
        var c = Novo(pasta);
        Assert.Equal(esperado, Caminho(c));
        Assert.DoesNotContain("--repo", c.Argumentos);
        Assert.Equal(esperado, LocaisContainer.Traduzir(pasta));
    }

    [Theory]
    [InlineData(@"D:\Projetos\Faturamento")]
    [InlineData(@"C:\FontesAntigas\X")]
    [InlineData(@"C:\openspec")]
    [InlineData(@"C:\openspec\ERPx")]
    public void Pasta_fora_dos_locais_e_recusada(string pasta)
    {
        var e = Assert.Throws<ArgumentException>(() => Novo(pasta));
        Assert.Equal(LocaisContainer.MensagemFora, e.Message);
        Assert.DoesNotContain("Windows", e.Message);
    }

    [Theory]
    [InlineData("/workspace/Faturamento", "Faturamento", true)]
    [InlineData("/openspec/ERP/Faturamento", @"C:\openspec\ERP\Faturamento", true)]
    [InlineData("/workspace/Grupo/Faturamento/", @"C:\Fontes\Grupo\Faturamento", true)]
    [InlineData("/workspace/Outro", @"C:\openspec\ERP\Faturamento", false)]
    [InlineData("/workspace/Faturamento", @"D:\Projetos\Faturamento", false)]
    public void Sessao_do_container_e_associada_ao_repositorio(string cwd, string repositorio, bool coincide) => Assert.Equal(coincide, RegrasVinculo.PastaCoincide(cwd, repositorio));
}

public class AberturaContainerTests
{
    private const string Id = "0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c10";

    private static (AbrirSessaoService Abertura, ArquivoDeDados Dados, TerminaisFalso Disparador, PastaTemporaria Pasta) Novo()
    {
        var (dados, pasta) = ApoioVinculoAutomatico.NovoDados("CHG-142");
        var disparador = new TerminaisFalso();
        return (new AbrirSessaoService(dados, new ProcessosFalso(), disparador, new RelogioFalso(Fabrica.Agora), () => Guid.Parse(Id)), dados, disparador, pasta);
    }

    private static RepositorioCadastrado Repo(ArquivoDeDados d, string demanda = "CHG-142") => d.Carregar().Demandas.Single(x => x.Id == demanda).Repositorios.Single();

    [Fact]
    public void Claude_novo_abre_e_registra_no_container()
    {
        var (abertura, dados, disparador, pasta) = Novo();
        using var _ = pasta;
        Assert.True(abertura.Nova("CHG-142", "Faturamento", Agente.Claude, null).Ok);
        Assert.Single(Repo(dados).Sessoes);
        Assert.Contains("datapilot-agente", Assert.Single(disparador.Comandos).Argumentos);
    }

    [Fact]
    public void Codex_novo_registra_o_lancamento_e_reabre_no_container()
    {
        var (abertura, dados, disparador, pasta) = Novo();
        using var _ = pasta;
        Assert.True(abertura.Nova("CHG-142", "Faturamento", Agente.Codex, null).Ok);
        Assert.Single(Repo(dados).Lancamentos);

        Assert.True(abertura.ReabrirLancamento(Id).Ok);
        Assert.Contains("datapilot-agente", disparador.Comandos[1].Argumentos);
    }

    [Fact]
    public void Retomada_ignora_o_container_gravado_por_versao_anterior()
    {
        var (abertura, dados, disparador, pasta) = Novo();
        using var _ = pasta;
        Assert.True(abertura.Nova("CHG-142", "Faturamento", Agente.Claude, null).Ok);
        using (var edicao = dados.Editar())
        {
            edicao.Raiz["configuracoes"] = new JsonObject { ["container"] = "outro" };
            Assert.True(edicao.Gravar().Ok);
        }

        Assert.True(abertura.Retomar(Repo(dados).Sessoes.Single()).Ok);

        Assert.Contains("datapilot-agente", disparador.Comandos[1].Argumentos);
    }

    [Fact]
    public void Retomada_de_sessao_nao_registrada_registra_e_abre_no_container()
    {
        var (abertura, dados, disparador, pasta) = Novo();
        using var _ = pasta;
        var pedido = PedidoVinculo.Criar(Fabrica.Sessao(TimeSpan.Zero, Id)).Valor!;

        Assert.True(abertura.RetomarNaoRegistrada(pedido, "Faturamento").Ok);

        Assert.Single(Repo(dados, "sem-demanda").Sessoes);
        Assert.Contains("datapilot-agente", Assert.Single(disparador.Comandos).Argumentos);
    }

    [Fact]
    public void Pasta_fora_dos_locais_nao_registra_nem_dispara()
    {
        var (abertura, dados, disparador, pasta) = Novo();
        using var _ = pasta;
        const string fora = @"D:\Projetos\Faturamento";
        new RepositorioService(dados).Vincular("CHG-142", fora);
        var antes = File.ReadAllText(dados.Caminho);

        foreach (var r in new[]
        {
            abertura.Nova("CHG-142", fora, Agente.Claude, null),
            abertura.Nova("CHG-142", fora, Agente.Codex, null),
            abertura.NovaEmSessoes(fora, Agente.Claude, null),
        })
            Assert.Equal(LocaisContainer.MensagemFora, r.Erro);

        Assert.Equal(antes, File.ReadAllText(dados.Caminho));
        Assert.Empty(disparador.Comandos);
    }
}

public class FalhaNaVerificacaoTests
{
    [Theory]
    [InlineData(Agente.Claude)]
    [InlineData(Agente.Codex)]
    public void Falha_na_verificacao_desfaz_o_registro(Agente agente)
    {
        var (dados, pasta) = ApoioVinculoAutomatico.NovoDados("CHG-142");
        using var _ = pasta;
        var processos = new ProcessosFalso(() => new ResultadoProcesso(1, "", "No such container"));

        var r = new AbrirSessaoService(dados, processos, new TerminaisFalso(), new RelogioFalso(Fabrica.Agora)).Nova("CHG-142", "Faturamento", agente, null);

        Assert.False(r.Ok);
        var repo = dados.Carregar().Demandas.Single().Repositorios.Single();
        Assert.Empty(repo.Sessoes);
        Assert.Empty(repo.Lancamentos);
    }
}
