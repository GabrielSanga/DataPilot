using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using EasyWindowsTerminalControl;
using Microsoft.Terminal.Wpf;

namespace DataPilot.Wpf.Features.Terminais;

/// <summary>Um terminal da faixa. O próprio controle inicia o processo ao ser carregado; aqui o painel só o observa e encerra.</summary>
public partial class TerminalView : UserControl
{
    #region "Variáveis"

    private static readonly TimeSpan LimiteDeInicio = TimeSpan.FromSeconds(15);

    private readonly Colagem _colagem = new();
    private TerminalAberto? _terminal;
    // Guardado à parte: ao sair da tela, o controle se desliga dele, mas um início atrasado ainda precisa ser encerrado.
    private TermPTY? _termo;
    private DispatcherTimer? _limite;
    private bool _desistiu;

    #endregion

    #region "Construtor"

    public TerminalView()
    {
        InitializeComponent();
        DataContextChanged += (_, e) =>
        {
            if (_terminal is null && e.NewValue is TerminalAberto terminal) Ligar(terminal);
        };
        IsVisibleChanged += (_, _) => Focar();
        // O WPF não destrói a janela nativa ao tirá-la da tela, e a biblioteca nunca solta o TermPTY, que segura o controle: sem isto, cada aba fechada fica na memória.
        Unloaded += (_, _) =>
        {
            if (!_desistiu) return;
            Controle.DisconnectConPTYTerm();
            Descartar(Controle);
        };
    }

    #endregion

    #region "Métodos (Override)"

    // O controle não copia nem cola pelo teclado. Marcar a tecla como tratada impede que ela chegue ao agente.
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key == Key.Tab && Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift)
        {
            e.Handled = true;
            if (_terminal?.Estado == EstadoTerminal.EmExecucao) ((ITerminalConnection)_termo!).WriteInput(Keyboard.Modifiers == ModifierKeys.Shift ? "\x1b[Z" : "\t");
            return;
        }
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
            // Antes do início ainda não há console para receber a colagem; a biblioteca falharia.
            else if (_terminal?.Estado == EstadoTerminal.EmExecucao && Clipboard.ContainsText())
            {
                e.Handled = true;
                ((ITerminalConnection)_termo!).WriteInput(Clipboard.GetText());
            }
        }
        catch (ExternalException) { } // área de transferência ocupada por outro programa: basta repetir o atalho
    }

    #endregion

    #region "Métodos (Private)"

    private void Ligar(TerminalAberto terminal)
    {
        _terminal = terminal;
        Controle.StartupCommandLine = terminal.LinhaDeComando;
        _termo = Controle.ConPTYTerm;
        _termo.TermReady += TermoPronto;
        // O botão direito (do controle) e o Ctrl+V passam por aqui antes de chegar ao agente.
        _termo.InterceptOutputToUITerminal = (ref Span<char> saida) => _colagem.Observar(saida);
        _termo.InterceptInputToTermApp = (ref Span<char> entrada) => entrada = _colagem.Preparar(entrada.ToString()).ToCharArray();
        terminal.EncerramentoPedido += (_, _) => Encerrar();
        _limite = new DispatcherTimer(LimiteDeInicio, DispatcherPriority.Normal, (_, _) => NaoIniciou(), Dispatcher);
    }

    // Chega fora da thread da interface.
    private void TermoPronto(object? sender, EventArgs e)
    {
        var termo = (TermPTY)sender!;
        termo.TermReady -= TermoPronto;
        var processo = termo.Process;
        Dispatcher.BeginInvoke(Iniciado);
        Task.Run(() =>
        {
            // Esperar um processo que já saiu pode lançar; nos dois casos ele terminou.
            try { processo.WaitForExit(); }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or ArgumentException) { }
            // A biblioteca só fecha o pseudoconsole quando a leitura da saída acaba, e ela só acaba com ele fechado: sem isto, o OpenConsole.exe fica vivo.
            // A entrada ela também não fecha sozinha.
            try
            {
                termo.CloseStdinToApp();
                ((ITerminalConnection)termo).Close();
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or ObjectDisposedException or IOException) { }
            termo.InterceptInputToTermApp = null;
            termo.InterceptOutputToUITerminal = null;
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
        try { _termo?.StopExternalTermOnly(); }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or ArgumentException) { } // já terminou
    }

    private static void Descartar(DependencyObject elemento)
    {
        if (elemento is HwndHost janela)
        {
            janela.Dispose();
            return;
        }
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(elemento); i++) Descartar(VisualTreeHelper.GetChild(elemento, i));
    }

    // Depois do layout: no instante em que a aba aparece, a janela nativa ainda pode não aceitar o foco.
    private void Focar() => Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
    {
        if (IsVisible) Controle.Focus();
    });

    #endregion
}
