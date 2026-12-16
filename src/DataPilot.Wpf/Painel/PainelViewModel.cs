using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Features.Configuracoes;
using DataPilot.Wpf.Features.Terminais;
using DataPilot.Wpf.Painel.LinhaDeSessao;
using DataPilot.Wpf.Painel.Sessoes;
using DataPilot.Wpf.Painel.Trabalhos;
using DataPilot.Wpf.Features.ProgressoOpenspec;
using DataPilot.Wpf.Painel.Visao;

namespace DataPilot.Wpf.Painel;

public sealed partial class PainelViewModel : ObservableObject, IDisposable
{
    private readonly TimeProvider _relogio;
    private readonly ArquivoDeDados _dados;
    private readonly string _pastaStatus;
    public SessoesViewModel Sessoes { get; }
    public TrabalhosViewModel Trabalhos { get; }
    public DadosDoPainel Dados { get; }
    public FaixaDeMensagem Faixa { get; } = new();
    public AbasDeTerminal Abas { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TituloSecao), nameof(IconeSecao), nameof(MostrandoSessoes), nameof(MostrandoTrabalhos), nameof(MostrandoEmBreve))]
    private Secao _secao = Secao.Sessoes;

    public PainelViewModel(string pasta, TimeProvider relogio, Dispatcher dispatcher, ArquivoDeDados dados, IProcessos processos, LeitorTasks leitorTasks)
    {
        _relogio = relogio;
        _dados = dados;
        _pastaStatus = pasta;
        Dados = new DadosDoPainel(pasta, relogio, dispatcher, dados, Abas, Faixa);
        Dados.Mudou += (_, _) => Atualizar();
        var acoes = new AcoesDeSessao(Dados, dados, processos, Abas, Faixa, leitorTasks.Raiz, relogio, dispatcher);
        Sessoes = new SessoesViewModel(Dados, acoes);
        Trabalhos = new TrabalhosViewModel(Dados, dados, acoes, leitorTasks, relogio);
    }

    public void Iniciar() => Dados.Iniciar();

    public string TituloSecao => Secao switch { Secao.Sessoes => "Sessões", Secao.Trabalhos => "Trabalhos", Secao.Agentes => "Agentes", Secao.Workflows => "Workflows", Secao.Execucoes => "Execuções", _ => "" };

    public string IconeSecao => Secao switch { Secao.Sessoes => "\uE8BD", Secao.Trabalhos => "\uE821", Secao.Agentes => "\uE99A", Secao.Workflows => "\uE9D5", Secao.Execucoes => "\uE768", _ => "" };

    // A tela à mostra no Detalhe: sempre uma só.
    public bool MostrandoSessoes => Secao == Secao.Sessoes;
    public bool MostrandoTrabalhos => Secao == Secao.Trabalhos;
    public bool MostrandoEmBreve => Secao is Secao.Agentes or Secao.Workflows or Secao.Execucoes;

    [RelayCommand]
    private void MostrarSecao(Secao secao)
    {
        Secao = secao;
        Trabalhos.VoltarParaLista();
        Abas.MostrarPainel();
    }

    [RelayCommand]
    private void AbrirConfiguracoes() => Dialogos.Mostrar(new ConfiguracoesWindow(new ConfiguracoesViewModel(new ConfiguracoesService(_dados), _pastaStatus, _dados.Caminho, _dados.Carregar())));

    // -------------------- TELA ------------------------------- \\

    private void Atualizar()
    {
        if (Dados.Retrato is not { } retrato) return;

        var visao = VisaoAgrupada.Montar(Dados.Estado.Demandas, retrato.Sessoes, Trabalhos.MostrarArquivadas, Sessoes.MostrarAntigas, _relogio, Dados.Estado.Excluidas, Abas.SessoesEmExecucao());
        Trabalhos.Atualizar(visao.Demandas);
        Sessoes.Atualizar(visao.Sessoes);
    }

    public void Dispose() => Dados.Dispose();
}

public enum Secao { Sessoes, Trabalhos, Agentes, Workflows, Execucoes }
