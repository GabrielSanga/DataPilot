using System.Text.Json.Nodes;
using DataPilot.Core.Linking;
using DataPilot.Core.Models;
using DataPilot.Tests.Helpers;
using DataPilot.Tests.Compartilhado;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Features.Repositorio;
using DataPilot.Wpf.Compartilhado;
using static DataPilot.Tests.Compartilhado.DadosPainelTests;

namespace DataPilot.Tests.Features.AbrirSessao;

/// <summary>O que a abertura e a retomada gravam no arquivo de dados.</summary>
public class RegistroDeSessaoTests
{
    private static Core.Models.Demanda Demanda(ArquivoDeDados dados, string id)
        => dados.Carregar().Demandas.Single(d => d.Id == id);

    private static string Texto(string caminho) => File.ReadAllText(caminho);

    private static PedidoVinculo Pedido(string id, Agente agente = Agente.Claude)
        => PedidoVinculo.Criar(new Sessao(agente, id, "/workspace/Faturamento", StatusGravado.Ativa, Fabrica.Agora)).Valor!;

    private static AbrirSessaoService Servico(ArquivoDeDados dados, string id = Id1, bool terminalFalha = false)
        => new(dados, new ProcessosFalso { Falhar = terminalFalha }, new RelogioFalso(Fabrica.Agora), () => Guid.Parse(id));

    // ---------- Registro de sessões ----------

    [Fact]
    public void Registra_sessao_do_claude_no_repositorio_da_demanda()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        new RepositorioService(dados).Vincular("A", "Faturamento");
        Assert.True(Servico(dados).Nova("A", "Faturamento", Agente.Claude, "implementação").Ok);
        var s = Demanda(dados, "A").Repositorios.Single().Sessoes.Single();
        Assert.Equal(Agente.Claude, s.Agente);
        Assert.Equal(Id1, s.SessionId);
        Assert.Equal("implementação", s.Rotulo);
        Assert.Equal(Fabrica.Agora, s.CriadaEm);
        Assert.Equal("A", s.DemandaId);
    }

    [Fact]
    public void Registra_na_demanda_certa_quando_a_pasta_esta_em_duas()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        dados.CriarDemanda("B", "B", null, Fabrica.Agora);
        new RepositorioService(dados).Vincular("A", "Faturamento");
        new RepositorioService(dados).Vincular("B", "Faturamento");
        Servico(dados).Nova("B", "Faturamento", Agente.Claude, null);
        Assert.Empty(Demanda(dados, "A").Repositorios.Single().Sessoes);
        Assert.Single(Demanda(dados, "B").Repositorios.Single().Sessoes);
    }

    [Fact]
    public void Registro_em_repositorio_ou_demanda_inexistente_falha()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        Assert.False(Servico(dados).Nova("A", "X", Agente.Claude, null).Ok);
        Assert.False(Servico(dados).Nova("Z", "X", Agente.Claude, null).Ok);
    }

    [Fact]
    public void Registro_com_identificador_ou_rotulo_invalido_falha()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        new RepositorioService(dados).Vincular("A", "X");
        // O identificador só vem de fora na retomada; nas sessões novas o painel o gera.
        Assert.False(Servico(dados).Retomar(new SessaoRegistrada(Agente.Claude, "x", "X", null, Fabrica.Agora, "A", "A")).Ok);
        Assert.False(Servico(dados).Nova("A", "X", Agente.Claude, "a;b").Ok);
        Assert.Empty(Demanda(dados, "A").Repositorios.Single().Sessoes);
    }

    [Fact]
    public void Registro_de_identificador_ja_existente_no_arquivo_e_recusado()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        dados.CriarDemanda("B", "B", null, Fabrica.Agora);
        new RepositorioService(dados).Vincular("A", "X");
        new RepositorioService(dados).Vincular("B", "X");
        Assert.True(dados.RegistrarSessao("A", "X", Agente.Claude, Id1.ToUpperInvariant(), null, Fabrica.Agora).Ok);
        Assert.False(Servico(dados).Nova("B", "X", Agente.Claude, null).Ok);
        Assert.Empty(Demanda(dados, "B").Repositorios.Single().Sessoes);
    }

    [Fact]
    public void Terminal_que_nao_abre_desfaz_so_o_registro_dele()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        new RepositorioService(dados).Vincular("A", "X");
        Assert.True(Servico(dados, Id2).Nova("A", "X", Agente.Claude, null).Ok);
        Assert.False(Servico(dados, Id1, terminalFalha: true).Nova("A", "X", Agente.Claude, null).Ok);
        Assert.Equal([Id2], Demanda(dados, "A").Repositorios.Single().Sessoes.Select(s => s.SessionId));
    }

    // ---------- Retomar sessão não registrada ----------

    [Fact]
    public void Retomada_registra_em_sessoes_no_repositorio_escolhido_com_vinculadaEm()
    {
        var (dados, pasta, caminho) = Novo(ArquivoDaEtapa3());
        using var _p = pasta;
        Assert.True(Servico(dados).RetomarNaoRegistrada(Pedido(Id2, Agente.Codex), "Estoque").Ok);
        var s = Assert.Single(Demanda(dados, "sem-demanda").Repositorios.Single(r => r.Pasta == "Estoque").Sessoes);
        Assert.Equal(Id2, s.SessionId);
        Assert.Equal(Agente.Codex, s.Agente);
        var no = JsonNode.Parse(Texto(caminho))!["demandas"]![0]!["repositorios"]![1]!["sessoes"]![0]!;
        Assert.Equal(Fabrica.Agora, DateTimeOffset.Parse((string)no["vinculadaEm"]!));
    }

    [Fact]
    public void Retomada_cria_a_entrada_sessoes_quando_o_arquivo_ainda_nao_a_tem()
    {
        var (dados, pasta, _) = Novo();
        using var _p = pasta;
        Assert.True(Servico(dados).RetomarNaoRegistrada(Pedido(Id2), "Estoque").Ok);
        var d = Assert.Single(dados.Carregar().Demandas);
        Assert.Equal("sem-demanda", d.Id);
        Assert.Equal(Id2, d.Repositorios.Single().Sessoes.Single().SessionId);
    }

    [Fact]
    public void Retomada_de_sessao_ja_registrada_falha()
    {
        var (dados, pasta, caminho) = Novo(ArquivoDaEtapa3());
        using var _p = pasta;
        var antes = Texto(caminho);
        Assert.False(Servico(dados).RetomarNaoRegistrada(Pedido(Id1), "Faturamento").Ok);
        Assert.Equal(antes, Texto(caminho));
    }
}
