using System.Windows.Controls;
using System.Windows.Input;

namespace DataPilot.Wpf.Painel.Sessoes;

public partial class SessoesView : UserControl
{
    public SessoesView() => InitializeComponent();

    public void FocarFiltro()
    {
        CampoFiltroRotulo.Focus();
        CampoFiltroRotulo.SelectAll();
    }

    private void CampoFiltro_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        e.Handled = true;
        ((TextBox)sender).Clear();
    }
}
