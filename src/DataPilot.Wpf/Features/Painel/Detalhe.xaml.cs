using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Wpf.Features.Painel;

public partial class Detalhe : UserControl
{
    public Detalhe() => InitializeComponent();

    public void FocarFiltro()
    {
        var painel = (PainelViewModel)DataContext;
        var campo = painel.MostrandoSessoes ? CampoFiltroRotulo : painel.MostrandoListaDeTrabalhos ? CampoFiltroTrabalhos : null;
        campo?.Focus();
        campo?.SelectAll();
    }

    // O botão acionado some junto com a tela dele; sem isto o foco do teclado se perde.
    private void Navegar_Click(object sender, RoutedEventArgs e) => Dispatcher.BeginInvoke(() => MoveFocus(new TraversalRequest(FocusNavigationDirection.First)), DispatcherPriority.Input);

    private void CampoFiltro_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        e.Handled = true;
        ((TextBox)sender).Clear();
    }

    private void MaisAcoes_Click(object sender, RoutedEventArgs e) => MaisAcoes.Abrir(sender, e);
}
