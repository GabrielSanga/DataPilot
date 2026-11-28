using System.Text.Json.Nodes;
using DataPilot.Core;
using DataPilot.Tests.Helpers;
using DataPilot.Tests.Compartilhado;
using DataPilot.Wpf.Features.Demanda;
using DataPilot.Wpf.Features.Repositorio;
using DataPilot.Wpf.Compartilhado;
using static DataPilot.Tests.Compartilhado.DadosPainelTests;

namespace DataPilot.Tests.Features.Demanda;

public class DemandaServiceTests
{
    private static DataPilot.Core.Demanda Demanda(ArquivoDeDados dados, string id)
        => dados.Carregar().Demandas.Single(d => d.Id == id);

    private static string Texto(string caminho) => File.ReadAllText(caminho);

    // ---------- Criar e editar trabalho (só pelo título) ----------

    [Fact]
    public void Cria_trabalho_so_com_titulo_e_gera_o_identificador()
    {
        var (dados, pasta, caminho) = Novo();
        using var _p = pasta;
        var r = new DemandaService(dados).Criar("Ajuste NF-e", Fabrica.Agora);
        Assert.True(r.Ok);
        Assert.Matches(@"\At[0-9a-f]{8}\z", r.Valor!);

        var no = JsonNode.Parse(Texto(caminho))!["demandas"]!.AsArray().Single()!;
        Assert.Equal(r.Valor, (string?)no["id"]);
        Assert.Equal("Ajuste NF-e", (string?)no["titulo"]);
        Assert.Equal(Fabrica.Agora, DateTimeOffset.Parse((string)no["criadaEm"]!));
        Assert.False((bool)no["arquivada"]!);
        Assert.Empty(no["repositorios"]!.AsArray());
        Assert.Null(no["openspecChange"]);
        Assert.Equal(Fabrica.Agora, Demanda(dados, r.Valor!).CriadaEm);
    }

    [Fact]
    public void Identificador_gerado_nao_colide_com_os_existentes()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        var primeiro = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000000");
        var segundo = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000000");
        Assert.Equal("taaaaaaaa", new DemandaService(dados).Criar("A", Fabrica.Agora, () => primeiro).Valor);

        // O gerador repete o primeiro valor (também em maiúsculas no arquivo): o painel tenta outro.
        var guids = new Queue<Guid>([primeiro, primeiro, segundo]);
        var r = new DemandaService(dados).Criar("B", Fabrica.Agora, guids.Dequeue);
        Assert.True(r.Ok);
        Assert.Equal("tbbbbbbbb", r.Valor);
        Assert.Equal(2, dados.Carregar().Demandas.Count);
    }

    [Fact]
    public void Aceita_titulo_de_80_caracteres()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        Assert.True(new DemandaService(dados).Criar(new string('t', 80), Fabrica.Agora).Ok);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a\nb")]
    [InlineData("tttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttttt")] // 81
    public void Criacao_com_titulo_invalido_e_recusada_sem_alterar_o_arquivo(string titulo)
    {
        var original = """{"demandas":[]}""";
        var (dados, pasta, caminho) = Novo(original);
        using var _p = pasta;
        var r = new DemandaService(dados).Criar(titulo, Fabrica.Agora);
        Assert.False(r.Ok);
        Assert.NotNull(r.Erro);
        Assert.Equal(original, Texto(caminho));
    }

    [Fact]
    public void Criar_trabalho_nao_cria_a_entrada_sessoes()
    {
        var (dados, pasta, caminho) = Novo();
        using var _p = pasta;
        var id = new DemandaService(dados).Criar("X", Fabrica.Agora).Valor!;
        new RepositorioService(dados).Vincular(id, "Faturamento");
        var demandas = JsonNode.Parse(Texto(caminho))!["demandas"]!.AsArray();
        Assert.Equal(id, (string?)Assert.Single(demandas)!["id"]);
    }

    [Fact]
    public void Editar_o_titulo_mantem_id_repositorios_e_sessoes()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        var id = new DemandaService(dados).Criar("Antigo", Fabrica.Agora).Valor!;
        new RepositorioService(dados).Vincular(id, "A");
        dados.RegistrarSessao(id, "A", Agente.Claude, Id1, null, Fabrica.Agora);

        Assert.True(new DemandaService(dados).Editar(id, "Novo").Ok);
        var d = Demanda(dados, id);
        Assert.Equal("Novo", d.Titulo);
        Assert.Equal([Id1], d.Repositorios.Single().Sessoes.Select(s => s.SessionId));
    }

    [Fact]
    public void Editar_com_titulo_invalido_ou_trabalho_inexistente_e_recusado()
    {
        var (dados, pasta, caminho) = Novo();
        using var _p = pasta;
        var id = new DemandaService(dados).Criar("A", Fabrica.Agora).Valor!;
        var antes = Texto(caminho);
        Assert.False(new DemandaService(dados).Editar(id, "").Ok);
        Assert.False(new DemandaService(dados).Editar(id, "a\nb").Ok);
        Assert.False(new DemandaService(dados).Editar("inexistente", "X").Ok);
        Assert.Equal(antes, Texto(caminho));
    }

    [Fact]
    public void Editar_preserva_o_openspec_change_antigo_da_demanda()
    {
        var json = """{"demandas":[{"id":"CHG-1","titulo":"A","openspecChange":"antiga","repositorios":[]}]}""";
        var (dados, pasta, caminho) = Novo(json);
        using var _p = pasta;
        Assert.True(new DemandaService(dados).Editar("CHG-1", "B").Ok);
        Assert.Equal("antiga", (string?)JsonNode.Parse(Texto(caminho))!["demandas"]![0]!["openspecChange"]);
    }

    [Fact]
    public void Sessoes_nao_pode_ser_editada_nem_arquivada()
    {
        var (dados, pasta, caminho) = Novo(ArquivoDaEtapa3());
        using var _p = pasta;
        var antes = Texto(caminho);
        Assert.False(new DemandaService(dados).Editar("sem-demanda", "Outro").Ok);
        Assert.False(new DemandaService(dados).Arquivar("sem-demanda").Ok);
        Assert.Equal(antes, Texto(caminho));
    }

    // ---------- Arquivar e desarquivar ----------

    [Fact]
    public void Arquiva_e_desarquiva()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        Assert.True(new DemandaService(dados).Arquivar("A").Ok);
        Assert.True(Demanda(dados, "A").Arquivada);
        Assert.True(new DemandaService(dados).Desarquivar("A").Ok);
        Assert.False(Demanda(dados, "A").Arquivada);
    }

    [Fact]
    public void Arquivar_demanda_inexistente_falha()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        Assert.False(new DemandaService(dados).Arquivar("X").Ok);
        Assert.False(new DemandaService(dados).Desarquivar("X").Ok);
    }

    [Fact]
    public void Arquivar_de_novo_e_recusado_sem_gravar()
    {
        var (dados, pasta, caminho) = Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        Assert.True(new DemandaService(dados).Arquivar("A").Ok);
        var antes = Texto(caminho);

        var r = new DemandaService(dados).Arquivar("A");

        Assert.Equal("O trabalho já está arquivado.", r.Erro);
        Assert.Equal(antes, Texto(caminho));
    }

    // ---------- Deletar ----------

    [Fact]
    public void Deletar_apaga_o_trabalho_e_preserva_o_resto_do_arquivo()
    {
        var json = $$"""
            {"extra":1,"demandas":[
              {"id":"A","titulo":"A","repositorios":[{"nome":"Faturamento","pasta":"Faturamento","sessoes":[
                {"agente":"claude","execucao":"container","sessionId":"{{Id1}}","criadaEm":"2026-11-13T10:05:00-03:00"}]}]},
              {"id":"B","titulo":"B","campoNovo":"x","repositorios":[]}]}
            """;
        var (dados, pasta, caminho) = Novo(json);
        using var _p = pasta;

        Assert.True(new DemandaService(dados).Deletar("a").Ok);

        var raiz = JsonNode.Parse(Texto(caminho))!;
        var restante = Assert.Single(raiz["demandas"]!.AsArray())!;
        Assert.Equal("B", (string?)restante["id"]);
        Assert.Equal("x", (string?)restante["campoNovo"]);
        Assert.Equal(1, (int)raiz["extra"]!);
        Assert.DoesNotContain(Id1, Texto(caminho));
    }

    [Fact]
    public void Deletar_tira_tambem_o_id_repetido()
    {
        var (dados, pasta, caminho) = Novo("""{"demandas":[{"id":"A","titulo":"A"},{"id":"a","titulo":"Cópia"}]}""");
        using var _p = pasta;

        Assert.True(new DemandaService(dados).Deletar("A").Ok);

        Assert.Empty(JsonNode.Parse(Texto(caminho))!["demandas"]!.AsArray());
    }

    [Fact]
    public void Deletar_recusa_sessoes_e_trabalho_inexistente_sem_gravar()
    {
        var (dados, pasta, caminho) = Novo(ArquivoDaEtapa3());
        using var _p = pasta;
        var antes = Texto(caminho);

        Assert.Equal("\"Sessões\" não pode ser deletada.", new DemandaService(dados).Deletar("sem-demanda").Erro);
        Assert.Equal("O trabalho X não existe.", new DemandaService(dados).Deletar("X").Erro);
        Assert.Equal(antes, Texto(caminho));
    }
}
