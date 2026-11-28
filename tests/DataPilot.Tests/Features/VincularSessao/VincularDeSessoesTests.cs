using System.Text.Json.Nodes;
using DataPilot.Core.Linking;
using DataPilot.Core.Models;
using DataPilot.Tests.Helpers;
using DataPilot.Tests.Compartilhado;
using DataPilot.Wpf.Features.Demanda;
using DataPilot.Wpf.Features.Repositorio;
using DataPilot.Wpf.Features.VincularSessao;
using DataPilot.Wpf.Compartilhado;
using static DataPilot.Tests.Compartilhado.DadosPainelTests;

namespace DataPilot.Tests.Features.VincularSessao;

public class VincularDeSessoesTests
{
    private static Core.Models.Demanda Demanda(ArquivoDeDados dados, string id)
        => dados.Carregar().Demandas.Single(d => d.Id == id);

    private static string Texto(string caminho) => File.ReadAllText(caminho);

    // ---------- Vincular a um trabalho a partir de "Sessões" ----------

    private static (ArquivoDeDados Dados, PastaTemporaria Pasta, string Caminho) ComSessaoEmSemDemanda()
    {
        var r = Novo(ArquivoDaEtapa3());
        r.Dados.CriarDemanda("CHG-142", "Ajuste NF-e", null, Fabrica.Agora);
        return r;
    }

    private static PedidoVinculo Pedido(string id, Agente agente = Agente.Claude)
        => PedidoVinculo.Criar(new Sessao(agente, id, "/workspace/Faturamento", StatusGravado.Ativa, Fabrica.Agora)).Valor!;

    [Fact]
    public void Vincular_sessao_registrada_em_sessoes_move_para_o_trabalho_e_vincula_o_repositorio()
    {
        var (dados, pasta, _) = ComSessaoEmSemDemanda();
        using var _p = pasta;
        Assert.True(new VincularSessaoService(dados).Vincular(Pedido(Id1), "CHG-142", "Faturamento", null, Fabrica.Agora).Ok);

        var semDemanda = Demanda(dados, "sem-demanda");
        Assert.Empty(semDemanda.Repositorios.Single(r => r.Pasta == "Faturamento").Sessoes);

        var repo = Assert.Single(Demanda(dados, "CHG-142").Repositorios);
        Assert.Equal("Faturamento", repo.Pasta);
        var s = Assert.Single(repo.Sessoes);
        Assert.Equal(Id1, s.SessionId);
        Assert.Equal("CHG-142", s.DemandaId);
        Assert.Equal("implementação", s.Rotulo); // sem rótulo escolhido, mantém o que tinha
    }

    [Fact]
    public void Vincular_sessao_movida_usa_o_repositorio_e_o_rotulo_escolhidos()
    {
        var (dados, pasta, _) = ComSessaoEmSemDemanda();
        using var _p = pasta;
        new RepositorioService(dados).Vincular("CHG-142", "Estoque");
        Assert.True(new VincularSessaoService(dados).Vincular(Pedido(Id1), "CHG-142", "Estoque", "novo", Fabrica.Agora).Ok);
        var s = Assert.Single(Demanda(dados, "CHG-142").Repositorios.Single().Sessoes);
        Assert.Equal("Estoque", s.Pasta);
        Assert.Equal("novo", s.Rotulo);
    }

    [Fact]
    public void Apos_vincular_o_identificador_consta_so_no_trabalho_de_destino()
    {
        var (dados, pasta, caminho) = ComSessaoEmSemDemanda();
        using var _p = pasta;
        new VincularSessaoService(dados).Vincular(Pedido(Id1), "CHG-142", "Faturamento", null, Fabrica.Agora);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(Texto(caminho), Id1));
    }

    [Fact]
    public void Vincular_preserva_campos_desconhecidos_da_sessao_movida()
    {
        var json = $$"""
        {"demandas":[
          {"id":"sem-demanda","titulo":"Sem demanda","repositorios":[{"pasta":"X","sessoes":[{"agente":"claude","execucao":"container","sessionId":"{{Id1}}","nota":"guardar"}]}]},
          {"id":"B","titulo":"B","repositorios":[]}]}
        """;
        var (dados, pasta, caminho) = Novo(json);
        using var _p = pasta;
        Assert.True(new VincularSessaoService(dados).Vincular(Pedido(Id1), "B", "X", null, Fabrica.Agora).Ok);
        var no = JsonNode.Parse(Texto(caminho))!["demandas"]![1]!["repositorios"]![0]!["sessoes"]![0]!;
        Assert.Equal("guardar", (string?)no["nota"]);
    }

    [Fact]
    public void Sessao_registrada_em_um_trabalho_nao_e_movida_por_vinculo()
    {
        var (dados, pasta, caminho) = ComSessaoEmSemDemanda();
        using var _p = pasta;
        new VincularSessaoService(dados).Vincular(Pedido(Id1), "CHG-142", "Faturamento", null, Fabrica.Agora);
        dados.CriarDemanda("OUTRO", "Outro", null, Fabrica.Agora);
        var antes = Texto(caminho);
        Assert.False(new VincularSessaoService(dados).Vincular(Pedido(Id1), "OUTRO", "Faturamento", null, Fabrica.Agora).Ok);
        Assert.Equal(antes, Texto(caminho));
    }

    [Fact]
    public void Vincular_a_trabalho_arquivado_ou_inexistente_falha_sem_alterar()
    {
        var (dados, pasta, caminho) = ComSessaoEmSemDemanda();
        using var _p = pasta;
        new DemandaService(dados).Arquivar("CHG-142");
        var antes = Texto(caminho);
        Assert.False(new VincularSessaoService(dados).Vincular(Pedido(Id1), "CHG-142", "Faturamento", null, Fabrica.Agora).Ok);
        Assert.False(new VincularSessaoService(dados).Vincular(Pedido(Id1), "NAO-EXISTE", "Faturamento", null, Fabrica.Agora).Ok);
        Assert.Equal(antes, Texto(caminho));
    }
}
