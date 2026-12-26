using DataPilot.Core;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Features.Demanda;
using DataPilot.Wpf.Features.Repositorio;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Tests.Features.AbrirSessao;

public class AbrirSessaoDemandaTests
{
    private const string IdFixo = "0b6f1c2e-5d1a-4c8e-9f3a-2b7d4e6a8c10";

    private static (AbrirSessaoService Abertura, ArquivoDeDados Dados, AbasDeTerminalFalso Disparador, PastaTemporaria Pasta) Novo()
    {
        var pasta = new PastaTemporaria();
        var dados = new ArquivoDeDados(Path.Combine(pasta.Caminho, "demandas.json"));
        dados.CriarDemanda("A", "A", Fabrica.Agora);
        dados.CriarDemanda("B", "B", Fabrica.Agora);
        new RepositorioService(dados).Vincular("A", "Faturamento");
        new RepositorioService(dados).Vincular("B", "Faturamento");
        var disparador = new AbasDeTerminalFalso();
        return (new AbrirSessaoService(dados, new ProcessosFalso(), disparador, new RelogioFalso(Fabrica.Agora), () => Guid.Parse(IdFixo)), dados, disparador, pasta);
    }

    [Fact]
    public void Mesma_pasta_em_duas_demandas_registra_na_demanda_indicada()
    {
        var (abertura, dados, disparador, pasta) = Novo();
        using var _ = pasta;
        Assert.True(abertura.NovaSessao("B", "Faturamento", Agente.Claude, null).Ok);

        var demandas = dados.Carregar().Demandas;
        Assert.Empty(demandas.Single(d => d.Id == "A").Repositorios.Single().Sessoes);
        var s = demandas.Single(d => d.Id == "B").Repositorios.Single().Sessoes.Single();
        Assert.Equal(IdFixo, s.SessionId);
        Assert.Equal("B", s.DemandaId);
        Assert.Equal("Claude", Assert.Single(disparador.Comandos).Titulo);
    }

    [Fact]
    public void Titulo_da_aba_leva_o_agente_e_o_rotulo()
    {
        var (abertura, _, disparador, pasta) = Novo();
        using var _ = pasta;
        abertura.NovaSessao("A", "Faturamento", Agente.Claude, "implementação");
        Assert.Equal("Claude - implementação", Assert.Single(disparador.Comandos).Titulo);
    }

    [Fact]
    public void Demanda_arquivada_ou_inexistente_nao_abre()
    {
        var (abertura, dados, disparador, pasta) = Novo();
        using var _ = pasta;
        new DemandaService(dados).Arquivar("A");
        Assert.False(abertura.NovaSessao("A", "Faturamento", Agente.Claude, null).Ok);
        Assert.False(abertura.NovaSessao("Z", "Faturamento", Agente.Claude, null).Ok);
        Assert.Empty(disparador.Comandos);
    }

    [Fact]
    public void Repositorio_de_outra_demanda_nao_abre()
    {
        var (abertura, dados, disparador, pasta) = Novo();
        using var _ = pasta;
        new RepositorioService(dados).Vincular("A", "Estoque");
        Assert.False(abertura.NovaSessao("B", "Estoque", Agente.Claude, null).Ok);
        Assert.Empty(disparador.Comandos);
    }
}
