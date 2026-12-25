using System.Windows;

namespace DataPilot.Wpf.Features.Configuracoes;

public partial class ConfiguracoesWindow : Window
{
    public ConfiguracoesWindow(ConfiguracoesViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
