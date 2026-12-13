using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Wpf.Features.Painel;

public partial class Detalhe : UserControl
{
    public Detalhe() => InitializeComponent();

    private void CampoFiltroRotulo_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        e.Handled = true;
        ((PainelViewModel)DataContext).FiltroRotulo = "";
    }

    private void MaisAcoes_Click(object sender, RoutedEventArgs e) => MaisAcoes.Abrir(sender, e);
}
