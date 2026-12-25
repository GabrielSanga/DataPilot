using System.Windows;
using System.Windows.Controls;

namespace DataPilot.Wpf.Features.Configuracoes;

public partial class ConfiguracoesWindow : Window
{
    public ConfiguracoesWindow(ConfiguracoesViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.Concluido += () => DialogResult = true;
        // O WPF não deixa ligar a senha por binding.
        CampoSenha.PasswordChanged += (_, _) => viewModel.Senha = CampoSenha.Password;
        // Depois de uma recusa, o foco vai para o primeiro campo com erro. O Click vem antes do command.
        Principal.Click += (_, _) => Dispatcher.BeginInvoke(() =>
        {
            Control? campo = viewModel.GetErrors(nameof(viewModel.Endereco)).Any() ? CampoEndereco
                : viewModel.GetErrors(nameof(viewModel.Colecao)).Any() ? CampoColecao
                : viewModel.GetErrors(nameof(viewModel.Usuario)).Any() ? CampoUsuario
                : viewModel.ErroSenha.Length > 0 ? CampoSenha
                : null;
            campo?.Focus();
        });
    }
}
