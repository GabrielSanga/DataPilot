using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using DataPilot.Wpf.Compartilhado;

namespace DataPilot.Wpf.Painel;

public partial class Detalhe : UserControl
{
    public Detalhe() => InitializeComponent();

    public void FocarFiltro()
    {
        var painel = (PainelViewModel)DataContext;
        if (painel.MostrandoSessoes) TelaSessoes.FocarFiltro();
        var campo = painel.MostrandoListaDeTrabalhos ? CampoFiltroTrabalhos : null;
        campo?.Focus();
        campo?.SelectAll();
    }

    // O botão acionado some junto com a tela dele; sem isto o foco do teclado se perde.
    private void Navegar_Click(object sender, RoutedEventArgs e) => Dispatcher.BeginInvoke(() => MoveFocus(new TraversalRequest(FocusNavigationDirection.First)), DispatcherPriority.Input);

    private void CampoFiltro_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        e.Handled = true;
        ((TextBox)sender).Clear();
    }

    private void MaisAcoes_Click(object sender, RoutedEventArgs e) => MaisAcoes.Abrir(sender, e);
}

public sealed class LarguraDoCard : IValueConverter
{
    public static readonly LarguraDoCard Instancia = new();

    // Arredonda para baixo: meio ponto a mais jogaria o segundo card para a linha de baixo.
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is double largura && largura >= 1080 ? Math.Floor(largura / 2) : value;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
