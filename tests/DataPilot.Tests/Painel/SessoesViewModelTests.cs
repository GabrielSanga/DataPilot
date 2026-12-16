using System.Windows.Threading;
using DataPilot.Core;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Painel;
using DataPilot.Wpf.Painel.LinhaDeSessao;
using DataPilot.Wpf.Painel.Sessoes;
using DataPilot.Wpf.Painel.Visao;

namespace DataPilot.Tests.Painel;

public sealed class SessoesViewModelTests : IDisposable
{
    private readonly PastaTemporaria _pasta;
    private readonly DadosDoPainel _dados;
    private readonly SessoesViewModel _sessoes;

    public SessoesViewModelTests()
    {
        var (arquivo, pasta) = ApoioVinculoAutomatico.NovoDados();
        _pasta = pasta;
        var faixa = new FaixaDeMensagem();
        _dados = new DadosDoPainel(pasta.Caminho, TimeProvider.System, Dispatcher.CurrentDispatcher, arquivo, new(), faixa);
        _sessoes = new SessoesViewModel(_dados, new AcoesDeSessao(_dados, arquivo, new ProcessosFalso(), new(), faixa, pasta.Caminho, TimeProvider.System, Dispatcher.CurrentDispatcher));
        _sessoes.Atualizar(new EntradaSessoes([Registrada("a", "ajuste"), Registrada("b", "revisão")], [], []));
    }

    public void Dispose()
    {
        _dados.Dispose();
        _pasta.Dispose();
    }

    private static SessaoNaVisao Registrada(string id, string rotulo) => new(new SessaoRegistrada(Agente.Claude, id, "Faturamento", rotulo, Fabrica.Agora, "sem-demanda"), null, false, "agora");

    private string[] NaLista() => [.. _sessoes.Itens.Select(i => i.SessionId)];

    [Fact]
    public void Filtro_casa_e_avisa_quando_nada_casa()
    {
        _sessoes.FiltroRotulo = "revisao";
        Assert.Equal(["b"], NaLista());
        Assert.False(_sessoes.SemSessoesNoFiltro);

        _sessoes.FiltroRotulo = "nada";
        Assert.Empty(NaLista());
        Assert.True(_sessoes.SemSessoesNoFiltro);
    }

    [Fact]
    public void Limpar_o_filtro_traz_todas_e_a_quantidade_nao_muda_com_ele()
    {
        _sessoes.FiltroRotulo = "ajuste";
        Assert.Equal(2, _sessoes.Quantidade);

        _sessoes.FiltroRotulo = "";
        Assert.Equal(["a", "b"], NaLista());
    }

    [Fact]
    public void Mostrar_antigas_avisa_que_mudou()
    {
        var avisos = 0;
        _dados.Mudou += (_, _) => avisos++;
        _sessoes.MostrarAntigas = true;
        Assert.Equal(1, avisos);
    }
}
