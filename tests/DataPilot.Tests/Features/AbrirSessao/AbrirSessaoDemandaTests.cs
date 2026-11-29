using DataPilot.Core;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Features.Demanda;
using DataPilot.Wpf.Features.Repositorio;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Features.VincularSessao;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Tests.Features.AbrirSessao;

public class AbrirSessaoDemandaTests
{
    private const string IdFixo = "0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c10";

    private static (AbrirSessaoService Abertura, ArquivoDeDados Dados, TerminaisFalso Disparador, PastaTemporaria Pasta) Novo()
    {
        var pasta = new PastaTemporaria();
        var dados = new ArquivoDeDados(Path.Combine(pasta.Caminho, "demandas.json"));
        dados.CriarDemanda("A", "A", null, Fabrica.Agora);
        dados.CriarDemanda("B", "B", null, Fabrica.Agora);
        new RepositorioService(dados).Vincular("A", "Faturamento");
        new RepositorioService(dados).Vincular("B", "Faturamento");
        var disparador = new TerminaisFalso();
        return (new AbrirSessaoService(dados, new ProcessosFalso(), disparador, new RelogioFalso(Fabrica.Agora), () => Guid.Parse(IdFixo)), dados, disparador, pasta);
    }

    [Fact]
    public void Mesma_pasta_em_duas_demandas_registra_na_demanda_indicada()
    {
        var (abertura, dados, disparador, pasta) = Novo();
        using var _ = pasta;
        Assert.True(abertura.Nova("B", "Faturamento", Agente.Claude, null).Ok);

        var demandas = dados.Carregar().Demandas;
        Assert.Empty(demandas.Single(d => d.Id == "A").Repositorios.Single().Sessoes);
        var s = demandas.Single(d => d.Id == "B").Repositorios.Single().Sessoes.Single();
        Assert.Equal(IdFixo, s.SessionId);
        Assert.Equal("B", s.DemandaId);
        Assert.Equal("B · Faturamento", Assert.Single(disparador.Comandos).Titulo);
    }

    [Fact]
    public void Titulo_da_aba_leva_o_id_da_demanda_e_o_rotulo()
    {
        var (abertura, _, disparador, pasta) = Novo();
        using var _ = pasta;
        abertura.Nova("A", "Faturamento", Agente.Claude, "implementação");
        Assert.Equal("A · Faturamento · implementação", Assert.Single(disparador.Comandos).Titulo);
    }

    [Fact]
    public void Demanda_arquivada_ou_inexistente_nao_abre()
    {
        var (abertura, dados, disparador, pasta) = Novo();
        using var _ = pasta;
        new DemandaService(dados).Arquivar("A");
        Assert.False(abertura.Nova("A", "Faturamento", Agente.Claude, null).Ok);
        Assert.False(abertura.Nova("Z", "Faturamento", Agente.Claude, null).Ok);
        Assert.Empty(disparador.Comandos);
    }

    [Fact]
    public void Repositorio_de_outra_demanda_nao_abre()
    {
        var (abertura, dados, disparador, pasta) = Novo();
        using var _ = pasta;
        new RepositorioService(dados).Vincular("A", "Estoque");
        Assert.False(abertura.Nova("B", "Estoque", Agente.Claude, null).Ok);
        Assert.Empty(disparador.Comandos);
    }

    [Fact]
    public void Retomar_sessao_vinculada_a_um_trabalho_abre_no_mesmo_repositorio()
    {
        var (abertura, dados, disparador, pasta) = Novo();
        using var _ = pasta;
        Assert.True(abertura.NovaEmSessoes("Faturamento", Agente.Claude, null).Ok);
        dados.CriarDemanda("C", "Meu trabalho", null, Fabrica.Agora);
        var pedido = PedidoVinculo.Criar(new Sessao(Agente.Claude, IdFixo, "/workspace/Faturamento", StatusGravado.Ativa, Fabrica.Agora)).Valor!;
        Assert.True(new VincularSessaoService(dados).Vincular(pedido, "C", "Faturamento", null, Fabrica.Agora).Ok);

        var sessao = dados.Carregar().Demandas.Single(d => d.Id == "C").Repositorios.Single().Sessoes.Single();
        Assert.True(abertura.Retomar(sessao).Ok);
        var comando = disparador.Comandos.Last();
        var args = comando.Argumentos;
        Assert.Equal("Meu trabalho · Faturamento", comando.Titulo);
        Assert.Equal(["--repo", "Faturamento", "--sessao", IdFixo, "--modo", "retomar"], args.TakeLast(6));
    }
}
