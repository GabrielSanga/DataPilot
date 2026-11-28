using System.Text.Json.Nodes;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Tests.Compartilhado;

public class EdicaoTests
{
    private static (ArquivoDeDados Dados, PastaTemporaria Pasta, string Caminho) Novo(string? conteudo = null)
        => DadosPainelTests.Novo(conteudo);

    [Fact]
    public void Arquivo_ilegivel_nao_e_gravado()
    {
        var (dados, pasta, caminho) = Novo("{ isto não é json");
        using var _ = pasta;

        using var edicao = dados.Editar();
        Assert.False(edicao.Ok);
        Assert.Contains("ilegível", edicao.Erro);
        var gravou = edicao.Gravar();

        Assert.Equal(edicao.Erro, gravou.Erro);
        Assert.Equal("{ isto não é json", File.ReadAllText(caminho));
    }

    [Fact]
    public async Task Sair_sem_gravar_nao_muda_o_arquivo_e_solta_a_trava()
    {
        const string original = """{"demandas":[]}""";
        var (dados, pasta, caminho) = Novo(original);
        using var _ = pasta;

        using (var edicao = dados.Editar())
            edicao.Raiz["demandas"]!.AsArray().Add(new JsonObject { ["id"] = "t1" });

        Assert.Equal(original, File.ReadAllText(caminho));
        // Outra thread só consegue editar se a trava foi solta.
        await Task.Run(() => { using var outra = dados.Editar(); }).WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void Campo_desconhecido_e_preservado()
    {
        var (dados, pasta, caminho) = Novo("""{"futuro":{"x":1},"demandas":[{"id":"sem-demanda","titulo":"Sessões","extra":"fica"}]}""");
        using var _ = pasta;

        using (var edicao = dados.Editar())
        {
            edicao.Demanda("sem-demanda")!["titulo"] = "Outro";
            Assert.True(edicao.Gravar().Ok);
        }

        var raiz = JsonNode.Parse(File.ReadAllText(caminho))!;
        Assert.Equal(1, (int?)raiz["futuro"]!["x"]);
        Assert.Equal("fica", (string?)raiz["demandas"]![0]!["extra"]);
        Assert.Equal("Outro", (string?)raiz["demandas"]![0]!["titulo"]);
    }

    [Fact]
    public void Erro_de_gravacao_vira_falha()
    {
        const string original = """{"demandas":[]}""";
        var (dados, pasta, caminho) = Novo(original);
        using var _ = pasta;

        using var edicao = dados.Editar();
        // Leitura compartilhada, sem permitir a troca do arquivo.
        using (new FileStream(caminho, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var gravou = edicao.Gravar();
            Assert.False(gravou.Ok);
            Assert.Contains("Não foi possível gravar", gravou.Erro);
        }

        Assert.Equal(original, File.ReadAllText(caminho));
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(caminho)!));
    }

    [Fact]
    public void Retirar_sessoes_remove_o_registro()
    {
        var (dados, pasta, _) = Novo(DadosPainelTests.ArquivoDaEtapa3());
        using var _p = pasta;

        using (var edicao = dados.Editar())
        {
            Assert.True(edicao.RetirarSessoes(DadosPainelTests.Id1));
            Assert.True(edicao.Gravar().Ok);
        }

        Assert.Empty(dados.Carregar().Demandas.Single().Repositorios.Single(r => r.Pasta == "Faturamento").Sessoes);
    }

    [Fact]
    public void Retirar_sessoes_preserva_as_outras()
    {
        var (dados, pasta, caminho) = Novo($$"""
            {"demandas":[{"id":"A","titulo":"A","repositorios":[{"pasta":"X","sessoes":[
              {"sessionId":"{{DadosPainelTests.Id1}}"},{"sessionId":"{{DadosPainelTests.Id2}}"}]}]}]}
            """);
        using var _p = pasta;

        using (var edicao = dados.Editar())
        {
            Assert.True(edicao.RetirarSessoes(DadosPainelTests.Id1));
            Assert.True(edicao.Gravar().Ok);
        }

        var restante = Assert.Single(JsonNode.Parse(File.ReadAllText(caminho))!["demandas"]![0]!["repositorios"]![0]!["sessoes"]!.AsArray());
        Assert.Equal(DadosPainelTests.Id2, (string?)restante!["sessionId"]);
    }

    [Fact]
    public void Retirar_sessao_desconhecida_devolve_falso()
    {
        var (dados, pasta, _) = Novo(DadosPainelTests.ArquivoDaEtapa3());
        using var _p = pasta;

        using var edicao = dados.Editar();

        Assert.False(edicao.RetirarSessoes(DadosPainelTests.Id3));
    }

    [Fact]
    public void Gravar_duas_vezes_e_bug()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;

        using var edicao = dados.Editar();
        Assert.True(edicao.Gravar().Ok);

        Assert.Throws<InvalidOperationException>(() => edicao.Gravar());
    }
}
