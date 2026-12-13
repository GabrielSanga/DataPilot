using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.Terminais;

namespace DataPilot.Wpf.Features.Painel;

public partial class MainWindow : Window
{

    #region "Variáveis"

    private PainelViewModel _ViewModel => (PainelViewModel)DataContext;

    #endregion

    #region "Construtor"

    public MainWindow()
        {
            InitializeComponent();
            DataContextChanged += (_, e) =>
            {
                if (e.NewValue is PainelViewModel painel) painel.Abas.PropertyChanged += AbasPropertyChanged;
            };
        }

    #endregion

    #region "Methods"

    private void AbasPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Ao voltar para "Trabalho" pelo teclado, o foco não pode ficar no terminal escondido.
        // Com o foco na janela nativa do terminal, o WPF não aponta elemento nenhum.
        if (e.PropertyName == nameof(AbasDeTerminal.Selecionado) && _ViewModel.Abas.MostrandoTrabalho && (Keyboard.FocusedElement is null || Terminais.IsKeyboardFocusWithin))
            FaixaDeAbas.FocarTrabalho();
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
            Lateral.FocarFiltro();
        }
        else if (e.Key == Key.N)
        {
            e.Handled = true;
            _ViewModel.NovaDemandaCommand.Execute(null);
        }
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

    private void Minimizar_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void Maximizar_Click(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
        else SystemCommands.MaximizeWindow(this);
    }

    private void Fechar_Click(object sender, RoutedEventArgs e) => SystemCommands.CloseWindow(this);

    private void MaisAcoes_Click(object sender, RoutedEventArgs e) => MaisAcoes.Abrir(sender, e);

    #endregion

}