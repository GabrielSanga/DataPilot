using System.Windows.Controls;

namespace DataPilot.Wpf.Painel;

public partial class Detalhe : UserControl
{
    public Detalhe() => InitializeComponent();

    public void FocarFiltro()
    {
        var painel = (PainelViewModel)DataContext;
        if (painel.MostrandoSessoes) TelaSessoes.FocarFiltro();
        else if (painel.MostrandoTrabalhos) TelaTrabalhos.FocarFiltro();
    }
}
