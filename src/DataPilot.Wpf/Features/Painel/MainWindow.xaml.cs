using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using DataPilot.Wpf.Features.Painel.Itens;
using DataPilot.Wpf.Features.Terminais;

namespace DataPilot.Wpf.Features.Painel;

public partial class MainWindow : Window
{

    #region "Variáveis"

    private PainelViewModel _ViewModel => (PainelViewModel)DataContext;

    private bool _sincronizandoSelecao;

    #endregion

    #region "Construtor"

    public MainWindow()
        {
            InitializeComponent();
            DataContextChanged += (_, e) =>
            {
                if (e.OldValue is INotifyPropertyChanged antigo) antigo.PropertyChanged -= VieModelPropertyChanged;
                if (e.NewValue is INotifyPropertyChanged novo) novo.PropertyChanged += VieModelPropertyChanged;
                if (e.NewValue is PainelViewModel painel) painel.Abas.PropertyChanged += AbasPropertyChanged;
            };
            SystemParameters.StaticPropertyChanged += ParametrosDoSistemaMudaram;
            Closed += (_, _) => SystemParameters.StaticPropertyChanged -= ParametrosDoSistemaMudaram;
            AplicarAltoContraste();
        }

    #endregion

    #region "Methods"

    private void VieModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(PainelViewModel.DemandaSelecionada):
                SincronizarSelecaoDaLista();
                break;
        }
    }
    private void SincronizarSelecaoDaLista()
    {
        _sincronizandoSelecao = true;
        try
        {
            var atual = _ViewModel.DemandaSelecionada;
            if (!ReferenceEquals(ListaDemandas.SelectedItem, atual))
                ListaDemandas.SelectedItem = atual;
        }
        finally { _sincronizandoSelecao = false; }
    }

    private void AbasPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Ao voltar para "Trabalho" pelo teclado, o foco não pode ficar no terminal escondido.
        // Com o foco na janela nativa do terminal, o WPF não aponta elemento nenhum.
        if (e.PropertyName == nameof(AbasDeTerminal.Selecionado) && _ViewModel.Abas.MostrandoTrabalho && (Keyboard.FocusedElement is null || Terminais.IsKeyboardFocusWithin))
            BotaoTrabalho.Focus();
    }

    private void ParametrosDoSistemaMudaram(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SystemParameters.HighContrast) or null) AplicarAltoContraste();
    }

    // shortcut: só a faixa de abas usa as cores do sistema; o resto do painel perdeu o alto contraste em b86d93f e pede um dicionário próprio.
    private void AplicarAltoContraste()
    {
        FaixaDeAbas.Resources.Clear();
        if (!SystemParameters.HighContrast) return;
        foreach (var chave in new[] { "Grafite", "GrafiteClaro", "Linha", "Desabilitado" })
            FaixaDeAbas.Resources[chave] = SystemColors.WindowTextBrush;
        FaixaDeAbas.Resources["Papel"] = SystemColors.WindowBrush;
        FaixaDeAbas.Resources["Realce"] = SystemColors.WindowBrush;
    }

    #endregion

    #region "Events"

    // Todos os atalhos num ponto só. Marcar a tecla como tratada impede que ela chegue ao terminal.
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        var modificadores = Keyboard.Modifiers;
        if (e.Key == Key.Tab && modificadores is ModifierKeys.Control or (ModifierKeys.Control | ModifierKeys.Shift))
        {
            e.Handled = true;
            if (modificadores.HasFlag(ModifierKeys.Shift)) _ViewModel.Abas.Anterior();
            else _ViewModel.Abas.Seguinte();
            return;
        }
        // Com o foco num terminal, o resto do teclado é do agente.
        if (modificadores != ModifierKeys.Control || (e.OriginalSource is Visual origem && Terminais.IsAncestorOf(origem))) return;
        if (e.Key == Key.F)
        {
            e.Handled = true;
            // O campo fica ao lado da lista, que continua à vista com qualquer aba.
            CampoFiltro.Focus();
            CampoFiltro.SelectAll();
        }
        else if (e.Key == Key.N)
        {
            e.Handled = true;
            _ViewModel.NovaDemandaCommand.Execute(null);
        }
    }

    private void CampoFiltro_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        e.Handled = true;
        _ViewModel.FiltroTexto = "";
    }

    private void CampoFiltroRotulo_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        e.Handled = true;
        _ViewModel.FiltroRotulo = "";
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (!e.Cancel && !_ViewModel.ConfirmarFechamento()) e.Cancel = true;
    }

    private void Inicio_Click(object sender, RoutedEventArgs e)
    {
        _ViewModel.DemandaSelecionada = null;
        _ViewModel.Abas.MostrarTrabalho();
    }

    // No clique e na tecla, e não só na mudança de seleção: o item já selecionado também volta para "Trabalho".
    private void ListaDemandas_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject origem && ItemsControl.ContainerFromElement(ListaDemandas, origem) is ListBoxItem)
            _ViewModel.Abas.MostrarTrabalho();
    }

    private void ListaDemandas_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Up or Key.Down or Key.Home or Key.End or Key.PageUp or Key.PageDown or Key.Enter or Key.Space)
            _ViewModel.Abas.MostrarTrabalho();
    }

    private void ListaDemandas_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_sincronizandoSelecao) return;
        if (e.AddedItems.Count > 0 && e.AddedItems[0] is DemandaItem item)
            _ViewModel.DemandaSelecionada = item;
    }

    private void MaisAcoes_Click(object sender, RoutedEventArgs e)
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

    #endregion

}