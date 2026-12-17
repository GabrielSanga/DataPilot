using System.ComponentModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using DataPilot.Wpf.Features.Terminais;

namespace DataPilot.Wpf.Painel;

public partial class MainWindow : Window
{
    #region "Variáveis"

    private PainelViewModel _ViewModel => (PainelViewModel)DataContext;

    #endregion

    #region "Construtor"

    public MainWindow()
    {
        InitializeComponent();

        // Pop-up de atualização
        PainelAtualizacao.CustomPopupPlacementCallback = (painel, sino, _) => [new CustomPopupPlacement(new Point(sino.Width - painel.Width, -painel.Height), PopupPrimaryAxis.Horizontal)];

        DataContextChanged += (_, e) =>
        {
            if (e.NewValue is PainelViewModel painel) painel.Abas.PropertyChanged += AbasPropertyChanged;
        };
    }

    #endregion

    #region "Botões da barra de título"

    private void Minimizar_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void Maximizar_Click(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
        else SystemCommands.MaximizeWindow(this);
    }

    private void Fechar_Click(object sender, RoutedEventArgs e) => SystemCommands.CloseWindow(this);

    #endregion

    #region "Métodos (Private)"

    private void AbasPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Ao voltar para a aba fixa pelo teclado, o foco não pode ficar no terminal escondido.
        // Com o foco na janela nativa do terminal, o WPF não aponta elemento nenhum.
        if (e.PropertyName == nameof(AbasDeTerminal.Selecionado) && _ViewModel.Abas.MostrandoPainel && (Keyboard.FocusedElement is null || Terminais.IsKeyboardFocusWithin))
            BotaoPainel.Focus();
    }

    private void FocarFiltro()
    {
        if (_ViewModel.MostrandoSessoes) TelaSessoes.FocarFiltro();
        else if (_ViewModel.MostrandoTrabalhos) TelaTrabalhos.FocarFiltro();
    }

    #endregion

    #region "Eventos"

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
            _ViewModel.Abas.MostrarPainel();
            // Depois do layout e do foco que a troca de aba põe na faixa.
            Dispatcher.BeginInvoke(FocarFiltro, DispatcherPriority.Input);
        }
        else if (e.Key == Key.N)
        {
            e.Handled = true;
            if (_ViewModel.Sessoes.NovaSessaoCommand.CanExecute(null)) _ViewModel.Sessoes.NovaSessaoCommand.Execute(null);
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (!e.Cancel && !_ViewModel.Abas.ConfirmarFechamento()) e.Cancel = true;
    }

    private void Inicio_Click(object sender, RoutedEventArgs e)
    {
        _ViewModel.MostrarSecaoCommand.Execute(Secao.Sessoes);
    }

    private void Sino_Click(object sender, RoutedEventArgs e) => PainelAtualizacao.IsOpen = true;
    private void PainelAtualizacao_Opened(object? sender, EventArgs e)
    {
        Sino.IsHitTestVisible = false;
        ConteudoAtualizacao.Focus();
    }
    private void PainelAtualizacao_Closed(object? sender, EventArgs e) => Dispatcher.BeginInvoke(() => Sino.IsHitTestVisible = true, DispatcherPriority.Input);
    private void ConteudoAtualizacao_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        e.Handled = true;
        PainelAtualizacao.IsOpen = false;
        Sino.Focus();
    }

    #endregion
}
