using System.Windows.Threading;
using DataPilot.Core;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Features.PastaDeStatus;
using DataPilot.Wpf.Features.Terminais;
using DataPilot.Wpf.Painel;

namespace DataPilot.Tests.Painel;

public sealed class DadosDoPainelTests : IDisposable
{
    private readonly ArquivoDeDados _arquivo;
    private readonly PastaTemporaria _pasta;
    private readonly AbasDeTerminal _abas = new();

    public DadosDoPainelTests() => (_arquivo, _pasta) = ApoioVinculoAutomatico.NovoDados("alfa");

    public void Dispose() => _pasta.Dispose();

    private DadosDoPainel Novo() => new(_pasta.Caminho, new RelogioFalso(ApoioVinculoAutomatico.Base.AddMinutes(5)), Dispatcher.CurrentDispatcher, _arquivo, _abas);

    [Fact]
    public void Arquivo_ilegivel_deixa_indisponivel_com_o_aviso()
    {
        File.WriteAllText(_arquivo.Caminho, "{");
        using var dados = Novo();
        Assert.False(dados.Disponivel);
        Assert.StartsWith("Dados do painel indisponíveis:", dados.AvisoDados);
    }

    [Fact]
    public void Concluir_com_falha_rele_e_mostra_o_erro()
    {
        using var dados = Novo();
        _arquivo.CriarDemanda("beta", "beta", ApoioVinculoAutomatico.Base);
        dados.Concluir(Resultado.Falha("falhou"));
        Assert.Equal(2, dados.Estado.Demandas.Count);
        Assert.True(dados.TemMensagem);
        Assert.Equal("falhou", dados.Mensagem);

        dados.FecharMensagemCommand.Execute(null);
        Assert.False(dados.TemMensagem);
        Assert.Equal("", dados.Mensagem);
    }

    [Fact]
    public void Concluir_com_sucesso_tira_o_erro_anterior()
    {
        using var dados = Novo();
        dados.MostrarErro("pasta recusada");
        dados.Concluir(Resultado.Sucesso);
        Assert.False(dados.TemMensagem);
        Assert.Equal("", dados.Mensagem);
    }

    [Fact]
    public void Falha_no_vinculo_nao_impede_a_tela_de_recarregar()
    {
        _arquivo.RegistrarLancamento("alfa", "Faturamento", Agente.Codex, ApoioVinculoAutomatico.L1, null, ApoioVinculoAutomatico.Base);
        using var dados = Novo();
        Assert.ThrowsAny<Exception>(() => dados.Receber(new RetratoPasta(true, [null!])));
        Assert.NotNull(dados.Retrato);
    }

    [Fact]
    public void Avisar_nao_rele_o_arquivo()
    {
        using var dados = Novo();
        var avisos = 0;
        dados.Mudou += (_, _) => avisos++;
        _arquivo.CriarDemanda("beta", "beta", ApoioVinculoAutomatico.Base);
        dados.Avisar();
        Assert.Equal(1, avisos);
        Assert.Single(dados.Estado.Demandas);
    }

    [Fact]
    public void Retrato_com_sessao_vinculavel_avisa_uma_vez_com_a_aba_na_sessao_nova()
    {
        _arquivo.RegistrarLancamento("alfa", "Faturamento", Agente.Codex, ApoioVinculoAutomatico.L1, null, ApoioVinculoAutomatico.Base);
        using var dados = Novo();
        _abas.Abrir(new ComandoTerminal("A", ["exec"], "datapilot-agente", ApoioVinculoAutomatico.L1));
        var vistos = new List<string?>();
        dados.Mudou += (_, _) => vistos.Add(_abas.Terminais[0].SessaoId);

        dados.Receber(new RetratoPasta(true, [ApoioVinculoAutomatico.Codex(ApoioVinculoAutomatico.S1, ApoioVinculoAutomatico.Base.AddMinutes(1))]));

        Assert.Equal([ApoioVinculoAutomatico.S1], vistos);
    }
}
