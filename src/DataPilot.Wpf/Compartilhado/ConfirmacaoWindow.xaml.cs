using System.Windows;

namespace DataPilot.Wpf.Compartilhado;

public partial class ConfirmacaoWindow : Window
{
    public ConfirmacaoWindow(string titulo, string mensagem, string acao)
    {
        InitializeComponent();
        Titulo.Text = titulo;
        Mensagem.Text = mensagem;
        Confirmar.Content = acao;
        Loaded += (_, _) => Cancelar.Focus();
    }

    private void Confirmar_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
