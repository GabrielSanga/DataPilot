using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.AbrirSessao;
using DataPilot.Wpf.Painel.Itens;
using DataPilot.Wpf.Features.Terminais;
using DataPilot.Wpf.Painel.LinhaDeSessao;
using DataPilot.Wpf.Features.PastaDeStatus;
using DataPilot.Wpf.Features.ProgressoOpenspec;
using DataPilot.Wpf.Painel.Visao;

namespace DataPilot.Wpf.Painel;

public sealed partial class PainelViewModel : ObservableObject, IDisposable
{
    private readonly TimeProvider _relogio;
    private readonly ArquivoDeDados _dados;
    private readonly string _pastaStatus;
    private readonly LeitorTasks _leitorTasks;
    private readonly ICollectionView _vista;
    public ObservableCollection<DemandaItem> Demandas { get; } = [];
    public ICollectionView DemandasFiltradas => _vista;
    public SessoesItem Sessoes { get; }
    public DadosDoPainel Dados { get; }
    public FaixaDeMensagem Faixa { get; } = new();
    public AbasDeTerminal Abas { get; } = new();
    internal AcoesDeSessao Acoes { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TituloSecao), nameof(IconeSecao), nameof(MostrandoSessoes), nameof(MostrandoListaDeTrabalhos), nameof(MostrandoDetalheDoTrabalho), nameof(MostrandoEmBreve))]
    private Secao _secao = Secao.Sessoes;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrandoListaDeTrabalhos), nameof(MostrandoDetalheDoTrabalho))]
    private DemandaItem? _demandaSelecionada;
    [ObservableProperty] private bool _trabalhoComTerminal;
    [ObservableProperty] private int _quantidadeTrabalhos;
    [ObservableProperty] private string _filtroTexto = "";
    [ObservableProperty] private string _filtroRotulo = "";
    [ObservableProperty] private bool _mostrarAntigas;
    [ObservableProperty] private bool _mostrarArquivadas;
    [ObservableProperty] private bool _semDemandas;
    [ObservableProperty] private bool _semDemandasNoFiltro;

    public PainelViewModel(string pasta, TimeProvider relogio, Dispatcher dispatcher, ArquivoDeDados dados, IProcessos processos, LeitorTasks leitorTasks)
    {
        _leitorTasks = leitorTasks;
        _relogio = relogio;
        _dados = dados;
        _vista = CollectionViewSource.GetDefaultView(Demandas);
        _vista.Filter = CasaComFiltro;

        _pastaStatus = pasta;
        Dados = new DadosDoPainel(pasta, relogio, dispatcher, dados, Abas, Faixa);
        Dados.Mudou += (_, _) => Atualizar();
        Acoes = new AcoesDeSessao(Dados, dados, processos, Abas, Faixa, leitorTasks.Raiz, relogio, dispatcher);
        Sessoes = new SessoesItem(Acoes);
    }

    public void Iniciar() => Dados.Iniciar();

    // ---------------- FILTRO E SELEÇÃO ---------------------- \\

    private bool CasaComFiltro(object o) => o is DemandaItem { Demanda: { } demanda } && FiltroDemandas.Casa(demanda, FiltroTexto);

    public string TituloSecao => Secao switch { Secao.Sessoes => "Sessões", Secao.Trabalhos => "Trabalhos", Secao.Agentes => "Agentes", Secao.Workflows => "Workflows", Secao.Execucoes => "Execuções", _ => "" };

    public string IconeSecao => Secao switch { Secao.Sessoes => "\uE8BD", Secao.Trabalhos => "\uE821", Secao.Agentes => "\uE99A", Secao.Workflows => "\uE9D5", Secao.Execucoes => "\uE768", _ => "" };

    // A tela à mostra no Detalhe: sempre uma só.
    public bool MostrandoSessoes => Secao == Secao.Sessoes;
    public bool MostrandoListaDeTrabalhos => Secao == Secao.Trabalhos && DemandaSelecionada is null;
    public bool MostrandoDetalheDoTrabalho => Secao == Secao.Trabalhos && DemandaSelecionada is not null;
    public bool MostrandoEmBreve => Secao is Secao.Agentes or Secao.Workflows or Secao.Execucoes;

    [RelayCommand]
    private void MostrarSecao(Secao secao)
    {
        Secao = secao;
        DemandaSelecionada = null;
        Abas.MostrarPainel();
    }

    [RelayCommand]
    private void EntrarNoTrabalho(DemandaItem trabalho) => DemandaSelecionada = trabalho;

    [RelayCommand]
    private void VoltarParaTrabalhos() => DemandaSelecionada = null;

    partial void OnFiltroTextoChanged(string value) => AtualizarFiltro();

    private void AtualizarFiltro()
    {
        // O Refresh recria as linhas e tira o foco do teclado: só quando o resultado do filtro muda.
        if (Demandas.Any(d => CasaComFiltro(d) != _vista.Contains(d))) _vista.Refresh();
        SemDemandasNoFiltro = !SemDemandas && _vista.IsEmpty;
    }

    partial void OnFiltroRotuloChanged(string value) => Atualizar();

    partial void OnMostrarAntigasChanged(bool value) => Atualizar();

    partial void OnMostrarArquivadasChanged(bool value) => Atualizar();

    partial void OnDemandaSelecionadaChanged(DemandaItem? value) => AtualizarProgresso();

    private void SelecionarPorChave(string chave)
    {
        Secao = Secao.Trabalhos;
        DemandaSelecionada = Demandas.FirstOrDefault(d => d.Chave == chave);
        Abas.MostrarPainel();
    }

    private static string Chave(string demandaId) => demandaId.ToLowerInvariant();

    // -------------------- TELA ------------------------------- \\

    private void Atualizar()
    {
        if (Dados.Retrato is not { } retrato) return;

        var visao = VisaoAgrupada.Montar(Dados.Estado.Demandas, retrato.Sessoes, MostrarArquivadas, MostrarAntigas, _relogio, Dados.Estado.Excluidas, Abas.SessoesEmExecucao());
        QuantidadeTrabalhos = visao.Demandas.Count;
        SemDemandas = QuantidadeTrabalhos == 0;
        TrabalhoComTerminal = visao.Demandas.Any(d => d.TerminalAberto);

        var linhas = visao.Demandas.Select(d => (Chave: Chave(d.Demanda.Id), Dado: d)).ToList();

        SincronizacaoColecao.Sincronizar(Demandas, linhas, d => d.Chave, l => l.Chave, l => new DemandaItem(l.Chave, this), (item, l) => item.Atualizar(l.Dado));
        Sessoes.Atualizar(visao.Sessoes, FiltroRotulo);

        // Deletado, ou arquivado com os arquivados ocultos: a tela volta para a lista.
        if (DemandaSelecionada is { } aberto && !Demandas.Contains(aberto)) DemandaSelecionada = null;
        AtualizarProgresso();
        AtualizarFiltro();
    }

    private void AtualizarProgresso()
    {
        if (DemandaSelecionada is not { Demanda: { } demanda } item) return;
        item.AplicarProgresso(_leitorTasks.LerRepositorios(demanda.Repositorios));
    }

    public void Dispose() => Dados.Dispose();
}

public enum Secao { Sessoes, Trabalhos, Agentes, Workflows, Execucoes }
