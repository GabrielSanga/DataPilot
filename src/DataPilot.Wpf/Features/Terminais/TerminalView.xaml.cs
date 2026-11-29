using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using EasyWindowsTerminalControl;
using Microsoft.Terminal.Wpf;

namespace DataPilot.Wpf.Features.Terminais;

/// <summary>Um terminal da faixa. O próprio controle inicia o processo ao ser carregado; aqui o painel só o observa e encerra.</summary>
public partial class TerminalView : UserControl
{
    private static readonly TimeSpan LimiteDeInicio = TimeSpan.FromSeconds(15);

    private readonly Colagem _colagem = new();
    private TerminalAberto? _terminal;
    private DispatcherTimer? _limite;
    private bool _desistiu;

    public TerminalView()
    {
        InitializeComponent();
        DataContextChanged += (_, e) =>
        {
            if (_terminal is null && e.NewValue is TerminalAberto terminal) Ligar(terminal);
        };
        IsVisibleChanged += (_, _) => Focar();
    }

    // O controle não copia nem cola pelo teclado. Marcar a tecla como tratada impede que ela chegue ao agente.
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (Keyboard.Modifiers != ModifierKeys.Control || e.Key is not (Key.C or Key.V)) return;
        try
        {
            if (e.Key == Key.C)
            {
                // Sem texto selecionado, o Ctrl+C segue para o agente.
                if (Controle.Terminal.GetSelectedText() is not { Length: > 0 } selecao) return;
                e.Handled = true;
                Clipboard.SetText(selecao);
            }
            else if (Clipboard.ContainsText())
            {
                e.Handled = true;
                ((ITerminalConnection)Controle.ConPTYTerm).WriteInput(Clipboard.GetText());
            }
        }
        catch (ExternalException) { } // área de transferência ocupada por outro programa: basta repetir o atalho
    }

    private void Ligar(TerminalAberto terminal)
    {
        _terminal = terminal;
        Controle.StartupCommandLine = terminal.LinhaDeComando;
        Controle.ConPTYTerm.TermReady += TermoPronto;
        // O botão direito (do controle) e o Ctrl+V passam por aqui antes de chegar ao agente.
        Controle.ConPTYTerm.InterceptOutputToUITerminal = (ref Span<char> saida) => _colagem.Observar(saida);
        Controle.ConPTYTerm.InterceptInputToTermApp = (ref Span<char> entrada) => entrada = _colagem.Preparar(entrada.ToString()).ToCharArray();
        terminal.EncerramentoPedido += (_, _) => Encerrar();
        _limite = new DispatcherTimer(LimiteDeInicio, DispatcherPriority.Normal, (_, _) => NaoIniciou(), Dispatcher);
    }

    // Chega fora da thread da interface.
    private void TermoPronto(object? sender, EventArgs e)
    {
        var processo = ((TermPTY)sender!).Process;
        Dispatcher.BeginInvoke(Iniciado);
        Task.Run(() =>
        {
            // Esperar um processo que já saiu pode lançar; nos dois casos ele terminou.
            try { processo.WaitForExit(); }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or ArgumentException) { }
            Dispatcher.BeginInvoke(Encerrado);
        });
    }

    private void Iniciado()
    {
        _limite!.Stop();
        // Pronto depois de a aba ter sido fechada ou dada como não iniciada: o processo não pode sobrar.
        if (_desistiu) Matar();
        else
        {
            _terminal!.Estado = EstadoTerminal.EmExecucao;
            Focar();
        }
    }

    private void Encerrado()
    {
        if (_terminal!.Estado != EstadoTerminal.EmExecucao) return;
        _terminal.Estado = EstadoTerminal.Encerrado;
        Controle.IsReadOnly = true;
    }

    private void NaoIniciou()
    {
        _limite!.Stop();
        if (_terminal!.Estado != EstadoTerminal.Iniciando) return;
        Encerrar();
        _terminal.Estado = EstadoTerminal.NaoIniciou;
        Controle.Visibility = Visibility.Collapsed;
        Falha.Visibility = Visibility.Visible;
    }

    private void Encerrar()
    {
        _desistiu = true;
        _limite!.Stop();
        Matar();
    }

    private void Matar()
    {
        try { Controle.ConPTYTerm.StopExternalTermOnly(); }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or ArgumentException) { } // já terminou
    }

    // Depois do layout: no instante em que a aba aparece, a janela nativa ainda pode não aceitar o foco.
    private void Focar() => Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
    {
        if (IsVisible) Controle.Focus();
    });
}
