using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Features.Ambiente;
using DataPilot.Wpf.Features.Atualizacao;
using DataPilot.Wpf.Painel;
using Velopack;
using Velopack.Locators;

namespace DataPilot.Wpf;

public partial class App : Application
{
    #region "Variáveis"

    private PainelViewModel? _ViewModel;

    #endregion

    #region "Entrada"

    [STAThread]
    private static void Main()
    {
        VelopackApp.Build().Run();

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }

    #endregion

    #region "Métodos (Override)"

    protected override void OnStartup(StartupEventArgs e)
    {
        // Sem as alças herdadas (entrada, saída e erro), o docker do terminal usa o pseudoconsole mesmo com a saída do painel redirecionada.
        foreach (var alca in new[] { -10, -11, -12 }) SetStdHandle(alca, IntPtr.Zero);

        base.OnStartup(e);

        // Cores do tema ou do alto contraste, antes de abrir a janela
        AplicarCores();
        SystemParameters.StaticPropertyChanged += ParametrosDoSistemaMudaram;

        // Capturando parâmetros recebidos
        var caminhoSessoes = LerParametro(e.Args, "--pasta-sessoes");
        var caminhoTrabalhos = LerParametro(e.Args, "--dados");
        var caminhoFontes = LerParametro(e.Args, "--raiz-fontes");
        var caminhoVersoes = LerParametro(e.Args, "--versoes");

        // Montando os objetos
        var pasta = caminhoSessoes ?? Constantes.PastaSessoesPadrao;
        // Falha (sem permissão, caminho inválido) cai no aviso de pasta indisponível do leitor.
        try { Directory.CreateDirectory(pasta); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { }
        var dados = new ArquivoDeDados(caminhoTrabalhos ?? ArquivoDeDados.CaminhoPadrao);

        var raiz = caminhoFontes ?? Constantes.RaizFontesPadrao;
        var processos = new Processos();
        var versaoInstalada = VelopackLocator.IsCurrentSet ? VelopackLocator.Current.CurrentlyInstalledVersion?.ToString() : null;
        var ambiente = versaoInstalada is null ? null : new PreparadorDoAmbiente(processos, new PastaDoAmbiente(), versaoInstalada, raiz);

        // Cria a ViewModel principal
        _ViewModel = new PainelViewModel(pasta, Dispatcher, dados, processos, raiz, new Atualizador(caminhoVersoes), ambiente);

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

    [DllImport("kernel32.dll")]
    private static extern bool SetStdHandle(int alca, IntPtr valor);

    private static string? LerParametro(string[] args, string nome)
    {
        for (var i = 0; i < args.Length - 1; i++)
            if (string.Equals(args[i], nome, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(args[i + 1]))
                return args[i + 1];
        return null;
    }

    private void ParametrosDoSistemaMudaram(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SystemParameters.HighContrast) or null) AplicarCores();
    }

    private void AplicarCores()
    {
        var nome = SystemParameters.HighContrast ? "CoresAltoContraste" : "Cores";
        Resources.MergedDictionaries[0] = new ResourceDictionary { Source = new Uri($"Compartilhado/{nome}.xaml", UriKind.Relative) };
    }

    private void ErroInesperado(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        var mensagem = "Ocorreu um erro inesperado e o painel foi recarregado. Confira a lista e tente de novo. " + $"Detalhe: {TextoExibicao.Limpar(e.Exception.Message)}";
        if (Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)?.DataContext is DialogoViewModel dialogo)
            dialogo.ErroGeral = mensagem;
        else
            _ViewModel!.Dados.MostrarErro(mensagem);
        // shortcut: se a própria releitura for o que falha, o app encerra como antes; tratar aqui se isso acontecer.
        _ViewModel!.Dados.Recarregar();
    }

    #endregion
}
