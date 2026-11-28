using System.Text.Json.Nodes;
using DataPilot.Core.Models;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Features.Repositorio;
using DataPilot.Wpf.Compartilhado;
using static DataPilot.Tests.Compartilhado.DadosPainelTests;

namespace DataPilot.Tests.Features.Repositorio;

public class RepositorioServiceTests
{
    private static Core.Models.Demanda Demanda(ArquivoDeDados dados, string id)
        => dados.Carregar().Demandas.Single(d => d.Id == id);

    private static string Texto(string caminho) => File.ReadAllText(caminho);

    // ---------- Cadastro de repositórios ----------

    [Fact]
    public void Vincula_repositorio_a_demanda()
    {
        var (dados, pasta, caminho) = Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        Assert.True(new RepositorioService(dados).Vincular("A", "Faturamento").Ok);
        Assert.Equal(["Faturamento"], Demanda(dados, "A").Repositorios.Select(r => r.Pasta));
        var repo = JsonNode.Parse(Texto(caminho))!["demandas"]![0]!["repositorios"]![0]!;
        Assert.Equal("Faturamento", (string?)repo["nome"]);
        Assert.Equal("Faturamento", (string?)repo["pasta"]);
    }

    [Fact]
    public void Demanda_com_dois_repositorios()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        new RepositorioService(dados).Vincular("A", "Faturamento");
        new RepositorioService(dados).Vincular("A", "Estoque");
        Assert.Equal(["Faturamento", "Estoque"], Demanda(dados, "A").Repositorios.Select(r => r.Pasta));
    }

    [Theory]
    [InlineData("com espaço")]
    [InlineData("a\\b")]
    [InlineData("a/b")]
    [InlineData("a;b")]
    [InlineData("..")]
    [InlineData("")]
    public void Vinculo_invalido_e_recusado_sem_alterar_o_arquivo(string nome)
    {
        var (dados, pasta, caminho) = Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        var antes = Texto(caminho);
        var r = new RepositorioService(dados).Vincular("A", nome);
        Assert.False(r.Ok);
        Assert.NotNull(r.Erro);
        Assert.Equal(antes, Texto(caminho));
    }

    [Fact]
    public void Nome_repetido_na_mesma_demanda_sem_diferenciar_caixa_e_recusado()
    {
        var (dados, pasta, caminho) = Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        new RepositorioService(dados).Vincular("A", "Faturamento");
        var antes = Texto(caminho);
        Assert.False(new RepositorioService(dados).Vincular("A", "faturamento").Ok);
        Assert.Equal(antes, Texto(caminho));
    }

    [Fact]
    public void Mesma_pasta_em_outra_demanda_e_aceita()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        dados.CriarDemanda("B", "B", null, Fabrica.Agora);
        Assert.True(new RepositorioService(dados).Vincular("A", "Faturamento").Ok);
        Assert.True(new RepositorioService(dados).Vincular("B", "Faturamento").Ok);
        Assert.All(dados.Carregar().Demandas, d => Assert.Equal(["Faturamento"], d.Repositorios.Select(r => r.Pasta)));
    }

    [Fact]
    public void Vincular_a_demanda_inexistente_falha()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        Assert.False(new RepositorioService(dados).Vincular("X", "A").Ok);
    }

    // ---------- Remoção de repositório ----------

    [Fact]
    public void Remove_repositorio_sem_sessoes_so_da_demanda()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        new RepositorioService(dados).Vincular("A", "X");
        new RepositorioService(dados).Vincular("A", "Y");
        Assert.True(new RepositorioService(dados).Remover("A", "x").Ok);
        Assert.Equal(["Y"], Demanda(dados, "A").Repositorios.Select(r => r.Pasta));
    }

    [Fact]
    public void Remover_repositorio_inexistente_falha()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        Assert.False(new RepositorioService(dados).Remover("A", "B").Ok);
        Assert.False(new RepositorioService(dados).Remover("Z", "B").Ok);
    }

    [Fact]
    public void Remover_repositorio_leva_as_sessoes_dele()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        new RepositorioService(dados).Vincular("A", "X");
        dados.RegistrarSessao("A", "X", Agente.Claude, Id1, null, Fabrica.Agora);
        Assert.True(new RepositorioService(dados).Remover("A", "X").Ok);
        Assert.Empty(Demanda(dados, "A").Repositorios);
    }

    [Fact]
    public void Remover_repositorio_nao_afeta_o_mesmo_repositorio_em_outra_demanda()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        dados.CriarDemanda("B", "B", null, Fabrica.Agora);
        new RepositorioService(dados).Vincular("A", "Faturamento");
        new RepositorioService(dados).Vincular("B", "Faturamento");
        dados.RegistrarSessao("B", "Faturamento", Agente.Claude, Id2, null, Fabrica.Agora);

        Assert.True(new RepositorioService(dados).Remover("A", "Faturamento").Ok);
        Assert.Empty(Demanda(dados, "A").Repositorios);
        var b = Demanda(dados, "B");
        Assert.Equal(["Faturamento"], b.Repositorios.Select(r => r.Pasta));
        Assert.Equal([Id2], b.Repositorios.Single().Sessoes.Select(s => s.SessionId));
    }
}
