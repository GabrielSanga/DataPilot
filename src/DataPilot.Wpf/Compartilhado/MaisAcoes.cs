using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace DataPilot.Wpf.Compartilhado;

public static class MaisAcoes
{
    /// <summary>Abre, alinhado ao botão, o menu de contexto do primeiro ancestral que tiver um.</summary>
    public static void Abrir(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement botao) return;

        DependencyObject? atual = VisualTreeHelper.GetParent(botao);
        while (atual is not null)
        {
            if (atual is FrameworkElement dono && dono.ContextMenu is { } menu)
            {
                var ponto = botao.TranslatePoint(new Point(0, botao.ActualHeight), dono);
                menu.PlacementTarget = dono;
                menu.Placement = PlacementMode.Relative;
                menu.HorizontalOffset = ponto.X;
                menu.VerticalOffset = ponto.Y;
                // O menu é compartilhado: depois de fechado, a posição volta ao padrão (teclado e botão direito).
                RoutedEventHandler? abriu = null;
                RoutedEventHandler? fechou = null;
                // O menu alinha a borda direita à do botão, que fica rente à borda da janela; a largura só se conhece ao abrir.
                abriu = (_, _) =>
                {
                    menu.Opened -= abriu;
                    menu.HorizontalOffset = Math.Max(0, ponto.X + botao.ActualWidth - menu.ActualWidth);
                };
                fechou = (_, _) =>
                {
                    menu.Closed -= fechou;
                    menu.ClearValue(ContextMenu.PlacementProperty);
                    menu.ClearValue(ContextMenu.HorizontalOffsetProperty);
                    menu.ClearValue(ContextMenu.VerticalOffsetProperty);
                };
                menu.Opened += abriu;
                menu.Closed += fechou;
                menu.IsOpen = true;
                e.Handled = true;
                return;
            }
            atual = VisualTreeHelper.GetParent(atual);
        }
    }
}
