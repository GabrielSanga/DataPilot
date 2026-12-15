using System.Collections.Specialized;
using System.Windows.Threading;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.Demanda;
using DataPilot.Wpf.Features.Painel;
using DataPilot.Wpf.Features.Painel.ProgressoOpenspec;

namespace DataPilot.Tests.Features.Painel;

public sealed class PainelViewModelTests : IDisposable
{
    private readonly ArquivoDeDados _dados;
    private readonly PastaTemporaria _pasta;
    private readonly PainelViewModel _painel;

    public PainelViewModelTests()
    {
        (_dados, _pasta) = ApoioVinculoAutomatico.NovoDados("alfa", "beta");
        _painel = new PainelViewModel(_pasta.Caminho, TimeProvider.System, Dispatcher.CurrentDispatcher, _dados, new ProcessosFalso(), new LeitorTasks(_pasta.Caminho));
        _painel.Iniciar();
        // A primeira leitura chega por uma thread do monitor e é entregue pela fila do Dispatcher.
        Assert.True(Espera.Ate(() => { Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background); return _painel.Demandas.Count == 2; }, TimeSpan.FromSeconds(10)));
    }

    public void Dispose()
    {
        _painel.Dispose();
        _pasta.Dispose();
    }

    private string[] NaLista() => [.. _painel.DemandasFiltradas.Cast<object>().Select(d => d.ToString()!)];

    private bool[] TelasAMostra() => [_painel.MostrandoSessoes, _painel.MostrandoListaDeTrabalhos, _painel.MostrandoDetalheDoTrabalho, _painel.MostrandoEmBreve];

    [Fact]
    public void Cada_secao_mostra_uma_tela_so()
    {
        Assert.Equal([true, false, false, false], TelasAMostra());
        _painel.MostrarSecaoCommand.Execute(Secao.Trabalhos);
        Assert.Equal([false, true, false, false], TelasAMostra());
        _painel.EntrarNoTrabalhoCommand.Execute(_painel.Demandas[0]);
        Assert.Equal([false, false, true, false], TelasAMostra());
        foreach (var secao in new[] { Secao.Agentes, Secao.Workflows, Secao.Execucoes })
        {
            _painel.MostrarSecaoCommand.Execute(secao);
            Assert.Equal([false, false, false, true], TelasAMostra());
        }
    }

    [Fact]
    public void Acionar_Trabalhos_no_detalhe_volta_para_a_lista()
    {
        _painel.MostrarSecaoCommand.Execute(Secao.Trabalhos);
        _painel.EntrarNoTrabalhoCommand.Execute(_painel.Demandas[0]);
        _painel.MostrarSecaoCommand.Execute(Secao.Trabalhos);
        Assert.True(_painel.MostrandoListaDeTrabalhos);
    }

    [Fact]
    public void Releitura_com_filtro_nao_refaz_a_lista()
    {
        _painel.FiltroTexto = "alfa";
        Assert.Equal(["alfa"], NaLista());

        var refeita = 0;
        ((INotifyCollectionChanged)_painel.DemandasFiltradas).CollectionChanged += (_, e) => refeita += e.Action == NotifyCollectionChangedAction.Reset ? 1 : 0;
        _painel.Recarregar();
        Assert.Equal(0, refeita);

        _painel.FiltroTexto = "";
        Assert.Equal(1, refeita);
        Assert.Equal(2, NaLista().Length);
    }

    [Fact]
    public void Trabalho_editado_sai_do_filtro_que_deixou_de_casar()
    {
        _painel.FiltroTexto = "alfa";
        Assert.True(new DemandaService(_dados).Editar("alfa", "gama").Ok);
        _painel.Recarregar();
        Assert.Empty(NaLista());
        Assert.True(_painel.SemDemandasNoFiltro);
    }

    [Fact]
    public void Filtro_sem_resultado_e_avisado()
    {
        Assert.False(_painel.SemDemandasNoFiltro);
        _painel.FiltroTexto = "nada";
        Assert.True(_painel.SemDemandasNoFiltro);
        _painel.FiltroTexto = "beta";
        Assert.False(_painel.SemDemandasNoFiltro);
    }

    [Fact]
    public void Trabalho_aberto_que_sai_da_lista_volta_para_a_lista()
    {
        _painel.MostrarSecaoCommand.Execute(Secao.Trabalhos);
        var aberto = _painel.Demandas[0];
        _painel.EntrarNoTrabalhoCommand.Execute(aberto);

        _painel.MostrarArquivadas = true;
        aberto.ArquivarCommand.Execute(null);
        Assert.Same(aberto, _painel.DemandaSelecionada);

        _painel.MostrarArquivadas = false;
        Assert.True(_painel.MostrandoListaDeTrabalhos);
    }
}
