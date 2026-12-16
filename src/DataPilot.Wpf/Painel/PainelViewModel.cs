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
using DataPilot.Wpf.Features.PastaDeStatus;
using DataPilot.Wpf.Features.ProgressoOpenspec;
using DataPilot.Wpf.Painel.Visao;

namespace DataPilot.Wpf.Painel;

public sealed partial class PainelViewModel : ObservableObject, IDisposable
{
    private readonly MonitorPasta _monitor;
    private readonly TimeProvider _relogio;
    private readonly Dispatcher _dispatcher;
    private readonly ArquivoDeDados _dados;
    private readonly string _pastaStatus;
    private readonly IProcessos _processos;
    private readonly LeitorTasks _leitorTasks;
    private RetratoPasta? _retrato;
    private EstadoDados _estadoDados = EstadoDados.Vazio;
    private readonly ICollectionView _vista;
    public ObservableCollection<DemandaItem> Demandas { get; } = [];
    public ICollectionView DemandasFiltradas => _vista;
    public SessoesItem Sessoes { get; }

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
    [ObservableProperty] private bool _pastaIndisponivel;
    [ObservableProperty] private string _aviso = "";
    [ObservableProperty] private bool _mostrarAntigas;
    [ObservableProperty] private bool _mostrarArquivadas;
    [ObservableProperty] private bool _semDemandas;
    [ObservableProperty] private bool _semDemandasNoFiltro;
    [ObservableProperty] private bool _dadosDisponiveis = true;
    [ObservableProperty] private string _avisoDados = "";
    [ObservableProperty] private string _mensagem = "";
    [ObservableProperty] private bool _mensagemEhErro;
    [ObservableProperty] private bool _temMensagem;

    public PainelViewModel(string pasta, TimeProvider relogio, Dispatcher dispatcher, ArquivoDeDados dados, IProcessos processos, LeitorTasks leitorTasks)
    {
        _leitorTasks = leitorTasks;
        _relogio = relogio;
        _dados = dados;
        _processos = processos;
        Sessoes = new SessoesItem(this);
        _vista = CollectionViewSource.GetDefaultView(Demandas);
        _vista.Filter = CasaComFiltro;

        _dispatcher = dispatcher;
        _pastaStatus = pasta;
        _monitor = new MonitorPasta(_pastaStatus);
        _monitor.RetratoAtualizado += r => _dispatcher.BeginInvoke(() => Receber(r));
        Abas.Mudou += (_, _) => Aplicar();

        Aviso = $"Pasta de status indisponível: {TextoExibicao.Limpar(_pastaStatus)}";

        RecarregarDados();
    }

    public void Iniciar() => _monitor.Iniciar();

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

    partial void OnFiltroRotuloChanged(string value) => Aplicar();

    partial void OnMostrarAntigasChanged(bool value) => Aplicar();

    partial void OnMostrarArquivadasChanged(bool value) => Aplicar();

    partial void OnDemandaSelecionadaChanged(DemandaItem? value) => AtualizarProgresso();

    private void SelecionarPorChave(string chave)
    {
        Secao = Secao.Trabalhos;
        DemandaSelecionada = Demandas.FirstOrDefault(d => d.Chave == chave);
        Abas.MostrarPainel();
    }

    private static string Chave(string demandaId) => demandaId.ToLowerInvariant();

    // -------------------- DADOS PAINEL ---------------------\\

    private void RecarregarDados()
    {
        _estadoDados = _dados.Carregar();
        DadosDisponiveis = _estadoDados.Disponivel;
        AvisoDados = _estadoDados.Disponivel ? "" : $"Dados do painel indisponíveis: {TextoExibicao.Limpar(_dados.Caminho)} ({TextoExibicao.Limpar(_estadoDados.Erro ?? "")}). "
              + "O arquivo não foi alterado; criar e alterar trabalhos, abrir e retomar estão desabilitados.";
    }

    internal void Recarregar()
    {
        RecarregarDados();
        Aplicar();
    }

    private void Concluir(Resultado resultado)
    {
        Recarregar();
        if (!resultado.Ok) MostrarErro(resultado.Erro);
    }

    // -------------------- MENSAGENS ----------------------- \\

    internal void MostrarErro(string mensagem)
    {
        Mensagem = mensagem;
        MensagemEhErro = true;
        TemMensagem = true;
    }

    private void MostrarInformacao(string mensagem)
    {
        Mensagem = mensagem;
        MensagemEhErro = false;
        TemMensagem = true;
    }

    [RelayCommand]
    private void FecharMensagem()
    {
        TemMensagem = false;
        Mensagem = "";
    }

    // -------------------- TELA ------------------------------- \\

    private void Receber(RetratoPasta retrato)
    {
        _retrato = retrato;
        RecarregarDados();
        // Sessões que correspondem a um lançamento pendente entram no card antes de a tela ser montada.
        if (retrato.Disponivel && VinculoAutomatico.Aplicar(_dados, _estadoDados, retrato.Sessoes, _relogio) is { Count: > 0 } vinculos)
        {
            // A aba aberta pelo lançamento passa a ser a da sessão vinculada.
            foreach (var v in vinculos) Abas.TrocarSessao(v.Lancamento.Id, v.Pedido.SessionId);
            RecarregarDados();
        }
        Aplicar();
    }

    private void Aplicar()
    {
        if (_retrato is null) return;
        PastaIndisponivel = !_retrato.Disponivel;

        var visao = VisaoAgrupada.Montar(_estadoDados.Demandas, _retrato.Sessoes, MostrarArquivadas, MostrarAntigas, _relogio, _estadoDados.Excluidas, Abas.SessoesEmExecucao());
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

    public void Dispose() => _monitor.Dispose();
}

public enum Secao { Sessoes, Trabalhos, Agentes, Workflows, Execucoes }
