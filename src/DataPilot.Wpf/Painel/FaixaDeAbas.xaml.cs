using System.Windows.Controls;

namespace DataPilot.Wpf.Painel;

public partial class FaixaDeAbas : UserControl
{
    public FaixaDeAbas() => InitializeComponent();

    public void FocarPainel() => BotaoPainel.Focus();
}
