using System.Windows;
using System.Windows.Threading;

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
            if (viewModel.HasErrors) FocarPendencia(viewModel);
        });
        // Com a pasta escolhida, Enter já abre a sessão, em vez de abrir a escolha de novo.
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(viewModel.Pasta)) return;
            Dispatcher.BeginInvoke(() =>
            {
                // Depois do layout: num caminho longo, o campo mostra o fim, que é o nome da pasta.
                CampoPasta.ScrollToHorizontalOffset(CampoPasta.ExtentWidth);
                FocarPendencia(viewModel);
            }, DispatcherPriority.Input);
        };
    }

    private void FocarPendencia(NovaSessaoViewModel viewModel)
    {
        // O erro marcado no rótulo só sai ao confirmar; aqui vale o texto atual.
        if (NovaSessaoViewModel.ValidarRotulo(viewModel.Rotulo) is not null) CampoRotulo.Focus();
        else if (viewModel.GetErrors(nameof(viewModel.Pasta)).Any()) BotaoPasta.Focus();
        else Principal.Focus();
    }
}
