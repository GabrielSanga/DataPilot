using System.Windows;
using System.Windows.Controls;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Wpf.Painel.LinhaDeSessao;

public partial class LinhaLancamento : UserControl
{
    public LinhaLancamento() => InitializeComponent();

    private void MaisAcoes_Click(object sender, RoutedEventArgs e) => MaisAcoes.Abrir(sender, e);
}
