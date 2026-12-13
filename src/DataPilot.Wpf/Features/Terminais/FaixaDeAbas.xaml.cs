using System.Windows.Controls;

namespace DataPilot.Wpf.Features.Terminais;

public partial class FaixaDeAbas : UserControl
{
    public FaixaDeAbas() => InitializeComponent();

    public void FocarTrabalho() => BotaoTrabalho.Focus();
}
