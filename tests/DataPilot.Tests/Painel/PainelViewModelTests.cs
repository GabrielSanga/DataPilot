using System.Windows.Threading;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Painel;
using DataPilot.Wpf.Features.ProgressoOpenspec;

namespace DataPilot.Tests.Painel;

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
        Assert.True(Espera.Ate(() => { Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background); return _painel.Trabalhos.Demandas.Count == 2; }, TimeSpan.FromSeconds(10)));
    }

    public void Dispose()
    {
        _painel.Dispose();
        _pasta.Dispose();
    }

    private bool[] TelasAMostra() => [_painel.MostrandoSessoes, _painel.MostrandoTrabalhos && _painel.Trabalhos.MostrandoLista, _painel.MostrandoTrabalhos && _painel.Trabalhos.MostrandoDetalhe, _painel.MostrandoEmBreve];

    [Fact]
    public void Cada_secao_mostra_uma_tela_so()
    {
        Assert.Equal([true, false, false, false], TelasAMostra());
        _painel.MostrarSecaoCommand.Execute(Secao.Trabalhos);
        Assert.Equal([false, true, false, false], TelasAMostra());
        _painel.Trabalhos.EntrarNoTrabalhoCommand.Execute(_painel.Trabalhos.Demandas[0]);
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
        _painel.Trabalhos.EntrarNoTrabalhoCommand.Execute(_painel.Trabalhos.Demandas[0]);
        _painel.MostrarSecaoCommand.Execute(Secao.Trabalhos);
        Assert.True(_painel.Trabalhos.MostrandoLista);
    }
}
