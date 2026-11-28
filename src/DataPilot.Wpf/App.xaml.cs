using System.IO;
using System.Windows;
using System.Windows.Threading;
using DataPilot.Core.Display;
using DataPilot.Core.Models;
using DataPilot.Core.OpenSpec;
using DataPilot.Core.Persistence;
using DataPilot.Core.Sessions;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.Painel;

namespace DataPilot.Wpf;

public partial class App : Application
{
    #region "Variáveis"

    private PainelViewModel? _ViewModel;

    #endregion

    #region "Métodos (Override)"

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Capturando parâmetros recebidos
        var caminhoSessoes = LerParametro(e.Args, "--pasta-status");
        var caminhoTrabalhos = LerParametro(e.Args, "--dados");
        var caminhoFontes = LerParametro(e.Args, "--raiz-fontes");

        // Montando os objetos
        var pasta = caminhoSessoes ?? Constantes.PastaStatusPadrao;
        // Falha (sem permissão, caminho inválido) cai no aviso de pasta indisponível do leitor.
        try { Directory.CreateDirectory(pasta); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { }
        var dados = new ArquivoDeDados(caminhoTrabalhos ?? ArquivoDeDados.CaminhoPadrao);
        var abertura = new AberturaSessao(dados, new DisparadorContainer(new DisparadorProcesso(), new ExecutorProcesso()), TimeProvider.System);
        var leitorTasks = new LeitorTasks(caminhoFontes ?? Constantes.RaizFontesPadrao);

        // Cria a ViewModel principal
        _ViewModel = new PainelViewModel(pasta, TimeProvider.System, Dispatcher, dados, abertura, leitorTasks);

        // Cria o WPF principal com a ViewModel
        var janela = new MainWindow { DataContext = _ViewModel };

        // Seta o WPF como janela principal
        MainWindow = janela;

        // Mostra a janela principal
        janela.Show();

        // Só depois de a janela existir há onde mostrar o erro; uma falha antes disso encerra o app.
        DispatcherUnhandledException += ErroInesperado;

        // Inicia os processos da ViewModel
        _ViewModel.Iniciar();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _ViewModel?.Dispose();
        base.OnExit(e);
    }

    #endregion

    #region "Métodos (Private)"

    /// <summary>
    /// Único lugar que captura o que ninguém esperava (bug ou estado impossível) na thread da tela: o painel continua
    /// aberto, mostra o erro no diálogo ativo (ou na faixa do painel) e relê os dados.
    /// </summary>
    private void ErroInesperado(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        var mensagem = "Ocorreu um erro inesperado e o painel foi recarregado. Confira a lista e tente de novo. "
            + $"Detalhe: {TextoExibicao.Limpar(e.Exception.Message)}";
        if (Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)?.DataContext is DialogoViewModel dialogo)
            dialogo.ErroGeral = mensagem;
        else
            _ViewModel!.MostrarErro(mensagem);
        // shortcut: se a própria releitura for o que falha, o app encerra como antes; tratar aqui se isso acontecer.
        _ViewModel!.Recarregar();
    }

    private static string? LerParametro(string[] args, string nome)
    {
        for (var i = 0; i < args.Length - 1; i++)
            if (string.Equals(args[i], nome, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(args[i + 1]))
                return args[i + 1];
        return null;
    }

    #endregion

}
