using System.Windows;

namespace DataPilot.Wpf.Features.AbrirSessao;

public partial class NovaSessaoWindow : Window
{
    public NovaSessaoWindow(NovaSessaoViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.Concluido += () => DialogResult = true;
        Loaded += (_, _) => CampoRotulo.Focus();
        // Depois de uma recusa, o foco volta ao campo. O Click vem antes do command.
        Principal.Click += (_, _) => Dispatcher.BeginInvoke(() =>
        {
            if (viewModel.HasErrors) CampoRotulo.Focus();
        });
    }
}
