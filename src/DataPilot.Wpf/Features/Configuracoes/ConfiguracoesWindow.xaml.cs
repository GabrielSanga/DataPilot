using System.Windows;

namespace DataPilot.Wpf.Features.Configuracoes;

public partial class ConfiguracoesWindow : Window
{
    public ConfiguracoesWindow(ConfiguracoesViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.Concluido += () => DialogResult = true;
        // Depois de uma recusa, o foco volta ao campo com o texto selecionado. O Click vem antes do command.
        Principal.Click += (_, _) => Dispatcher.BeginInvoke(() =>
        {
            if (!viewModel.HasErrors && viewModel.ErroGeral.Length == 0) return;
            CampoContainer.Focus();
            CampoContainer.SelectAll();
        });
    }
}
