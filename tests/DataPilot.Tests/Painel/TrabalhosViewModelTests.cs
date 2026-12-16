using System.Collections.Specialized;
using System.Windows.Threading;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.Demanda;
using DataPilot.Wpf.Features.PastaDeStatus;
using DataPilot.Wpf.Features.ProgressoOpenspec;
using DataPilot.Wpf.Painel;
using DataPilot.Wpf.Painel.LinhaDeSessao;
using DataPilot.Wpf.Painel.Trabalhos;
using DataPilot.Wpf.Painel.Visao;

namespace DataPilot.Tests.Painel;

public sealed class TrabalhosViewModelTests : IDisposable
{
    private readonly ArquivoDeDados _arquivo;
    private readonly PastaTemporaria _pasta;
    private readonly DadosDoPainel _dados;
    private readonly TrabalhosViewModel _trabalhos;

    public TrabalhosViewModelTests()
    {
        (_arquivo, _pasta) = ApoioVinculoAutomatico.NovoDados("alfa", "beta");
        var faixa = new FaixaDeMensagem();
        _dados = new DadosDoPainel(_pasta.Caminho, TimeProvider.System, Dispatcher.CurrentDispatcher, _arquivo, new(), faixa);
        var sessoes = new AcoesDeSessao(_dados, _arquivo, new ProcessosFalso(), new(), faixa, _pasta.Caminho, TimeProvider.System, Dispatcher.CurrentDispatcher);
        _trabalhos = new TrabalhosViewModel(_dados, _arquivo, sessoes, new LeitorTasks(_pasta.Caminho), TimeProvider.System);
        _dados.Mudou += (_, _) => _trabalhos.Atualizar(VisaoAgrupada.Montar(_dados.Estado.Demandas, [], _trabalhos.MostrarArquivadas, false, TimeProvider.System).Demandas);
        _dados.Recarregar();
    }

    public void Dispose()
    {
        _dados.Dispose();
        _pasta.Dispose();
    }

    private string[] NaLista() => [.. _trabalhos.DemandasFiltradas.Cast<object>().Select(d => d.ToString()!)];

    [Fact]
    public void Releitura_com_filtro_nao_refaz_a_lista()
    {
        _trabalhos.FiltroTexto = "alfa";
        Assert.Equal(["alfa"], NaLista());

        var refeita = 0;
        ((INotifyCollectionChanged)_trabalhos.DemandasFiltradas).CollectionChanged += (_, e) => refeita += e.Action == NotifyCollectionChangedAction.Reset ? 1 : 0;
        _dados.Recarregar();
        Assert.Equal(0, refeita);

        _trabalhos.FiltroTexto = "";
        Assert.Equal(1, refeita);
        Assert.Equal(2, NaLista().Length);
    }

    [Fact]
    public void Trabalho_editado_sai_do_filtro_que_deixou_de_casar()
    {
        _trabalhos.FiltroTexto = "alfa";
        Assert.True(new DemandaService(_arquivo).Editar("alfa", "gama").Ok);
        _dados.Recarregar();
        Assert.Empty(NaLista());
        Assert.True(_trabalhos.SemDemandasNoFiltro);
    }

    [Fact]
    public void Filtro_sem_resultado_e_avisado()
    {
        Assert.False(_trabalhos.SemDemandasNoFiltro);
        _trabalhos.FiltroTexto = "nada";
        Assert.True(_trabalhos.SemDemandasNoFiltro);
        _trabalhos.FiltroTexto = "beta";
        Assert.False(_trabalhos.SemDemandasNoFiltro);
    }

    [Fact]
    public void Trabalho_aberto_que_sai_da_lista_volta_para_a_lista()
    {
        // Sem retrato o painel não monta a tela; aqui o teste monta a cada aviso.
        var aberto = _trabalhos.Demandas[0];
        _trabalhos.EntrarNoTrabalhoCommand.Execute(aberto);

        _trabalhos.MostrarArquivadas = true;
        aberto.ArquivarCommand.Execute(null);
        Assert.Same(aberto, _trabalhos.DemandaSelecionada);

        _trabalhos.MostrarArquivadas = false;
        Assert.True(_trabalhos.MostrandoLista);
    }
}
