using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.Demanda;
using DataPilot.Wpf.Features.ProgressoOpenspec;
using DataPilot.Wpf.Features.Repositorio;
using DataPilot.Wpf.Painel.LinhaDeSessao;
using DataPilot.Wpf.Painel.Visao;

namespace DataPilot.Wpf.Painel.Trabalhos;

/// <summary>A seção Trabalhos: a lista, o trabalho aberto e as ações sobre eles.</summary>
public sealed partial class TrabalhosViewModel : ObservableObject
{
    private readonly DadosDoPainel _dados;
    private readonly ArquivoDeDados _arquivo;
    private readonly LeitorTasks _leitorTasks;
    private readonly TimeProvider _relogio;
    private readonly ICollectionView _vista;

    public ObservableCollection<DemandaItem> Demandas { get; } = [];
    public ICollectionView DemandasFiltradas => _vista;
    internal AcoesDeSessao Sessoes { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrandoLista), nameof(MostrandoDetalhe))]
    private DemandaItem? _demandaSelecionada;
    [ObservableProperty] private bool _terminalAberto;
    [ObservableProperty] private int _quantidade;
    [ObservableProperty] private string _filtroTexto = "";
    [ObservableProperty] private bool _mostrarArquivadas;
    [ObservableProperty] private bool _semDemandas;
    [ObservableProperty] private bool _semDemandasNoFiltro;

    internal TrabalhosViewModel(DadosDoPainel dados, ArquivoDeDados arquivo, AcoesDeSessao sessoes, LeitorTasks leitorTasks, TimeProvider relogio)
    {
        _dados = dados;
        _arquivo = arquivo;
        Sessoes = sessoes;
        _leitorTasks = leitorTasks;
        _relogio = relogio;
        _vista = CollectionViewSource.GetDefaultView(Demandas);
        _vista.Filter = CasaComFiltro;
    }

    private DemandaService ServicoDeDemanda => new(_arquivo);

    private RepositorioService ServicoDeRepositorio => new(_arquivo);

    public bool MostrandoLista => DemandaSelecionada is null;
    public bool MostrandoDetalhe => DemandaSelecionada is not null;

    public void Atualizar(IReadOnlyList<DemandaNaVisao> demandas)
    {
        Quantidade = demandas.Count;
        SemDemandas = Quantidade == 0;
        TerminalAberto = demandas.Any(d => d.TerminalAberto);

        var linhas = demandas.Select(d => (Chave: Chave(d.Demanda.Id), Dado: d)).ToList();
        SincronizacaoColecao.Sincronizar(Demandas, linhas, d => d.Chave, l => l.Chave, l => new DemandaItem(l.Chave, this), (item, l) => item.Atualizar(l.Dado));

        // Deletado, ou arquivado com os arquivados ocultos: a tela volta para a lista.
        if (DemandaSelecionada is { } aberto && !Demandas.Contains(aberto)) DemandaSelecionada = null;
        AtualizarProgresso();
        AtualizarFiltro();
    }

    // ---------------- FILTRO E SELEÇÃO ---------------------- \\

    private bool CasaComFiltro(object o) => o is DemandaItem { Demanda: { } demanda } && FiltroDemandas.Casa(demanda, FiltroTexto);

    [RelayCommand]
    private void EntrarNoTrabalho(DemandaItem trabalho) => DemandaSelecionada = trabalho;

    [RelayCommand]
    public void VoltarParaLista() => DemandaSelecionada = null;

    partial void OnFiltroTextoChanged(string value) => AtualizarFiltro();

    private void AtualizarFiltro()
    {
        // O Refresh recria as linhas e tira o foco do teclado: só quando o resultado do filtro muda.
        if (Demandas.Any(d => CasaComFiltro(d) != _vista.Contains(d))) _vista.Refresh();
        SemDemandasNoFiltro = !SemDemandas && _vista.IsEmpty;
    }

    partial void OnMostrarArquivadasChanged(bool value) => _dados.Avisar();

    partial void OnDemandaSelecionadaChanged(DemandaItem? value) => AtualizarProgresso();

    private void AtualizarProgresso()
    {
        if (DemandaSelecionada is not { Demanda: { } demanda } item) return;
        item.AplicarProgresso(_leitorTasks.LerRepositorios(demanda.Repositorios));
    }

    private static string Chave(string demandaId) => demandaId.ToLowerInvariant();

    // -------------------- AÇÕES ------------------------------ \\

    [RelayCommand]
    private void NovaDemanda()
    {
        if (!_dados.Disponivel) return;
        var viewModel = new DemandaViewModel(ServicoDeDemanda, _relogio);
        if (!Dialogos.Mostrar(new DemandaWindow(viewModel))) return;
        _dados.Recarregar();
        DemandaSelecionada = Demandas.FirstOrDefault(d => d.Chave == Chave(viewModel.IdCriado!));
    }

    public void EditarDemanda(DemandaItem item)
    {
        if (!_dados.Disponivel || item.Demanda is not { } demanda || !RegrasDemanda.PodeEditar(demanda)) return;
        if (Dialogos.Mostrar(new DemandaWindow(new DemandaViewModel(ServicoDeDemanda, _relogio, demanda))))
            _dados.Recarregar();
    }

    public void ArquivarDemanda(DemandaItem item)
    {
        if (!_dados.Disponivel || item.Demanda is not { } demanda) return;
        if (item.TerminalAberto && !Dialogos.Confirmar("Arquivar o trabalho?", "Este trabalho tem terminal aberto.", "Arquivar"))
            return;
        _dados.Concluir(ServicoDeDemanda.Arquivar(demanda.Id));
    }

    public void DesarquivarDemanda(DemandaItem item)
    {
        if (!_dados.Disponivel || item.Demanda is not { } demanda) return;
        _dados.Concluir(ServicoDeDemanda.Desarquivar(demanda.Id));
    }

    public void DeletarDemanda(DemandaItem item)
    {
        if (!_dados.Disponivel || item.Demanda is not { } demanda || !RegrasDemanda.PodeDeletar(demanda)) return;
        if (!Dialogos.Confirmar($"Deletar o trabalho {item.Titulo}?", "O trabalho é apagado do arquivo de dados, com os repositórios e as sessões registradas nele. " + "As conversas não são apagadas.", "Deletar trabalho"))
            return;

        _dados.Concluir(ServicoDeDemanda.Deletar(demanda.Id));
    }

    public void VincularRepositorio(DemandaItem item)
    {
        if (!_dados.Disponivel || item.Demanda is not { } demanda || !RegrasDemanda.PodeVincularRepositorio(demanda)) return;
        MostrarDialogoDeRepositorio(new VincularRepositorioViewModel(ServicoDeRepositorio, _leitorTasks.Raiz, demanda.Id));
    }

    public void TrocarChange(CardItem card)
    {
        if (!_dados.Disponivel) return;
        var demanda = _dados.Estado.Demandas.FirstOrDefault(d => string.Equals(d.Id, card.DemandaId, StringComparison.OrdinalIgnoreCase));
        var atual = demanda?.Repositorios.FirstOrDefault(r => string.Equals(r.Pasta, card.Pasta, StringComparison.OrdinalIgnoreCase))?.OpenspecChange;
        MostrarDialogoDeRepositorio(new VincularRepositorioViewModel(ServicoDeRepositorio, _leitorTasks.Raiz, card.DemandaId, card.Pasta, atual));
    }

    public void RemoverRepositorio(CardItem card)
    {
        if (!_dados.Disponivel) return;
        if (card.Sessoes.Count > 0)
        {
            var n = card.Sessoes.Count;
            var msg = n == 1 ? "A sessão registrada neste repositório deixará de poder ser retomada neste trabalho." : $"As {n} sessões registradas neste repositório deixarão de poder ser retomadas neste trabalho.";
            if (!Dialogos.Confirmar($"Remover o repositório {card.Pasta}?", msg, "Remover repositório")) return;
        }
        _dados.Concluir(ServicoDeRepositorio.Remover(card.DemandaId, card.Pasta));
    }

    private void MostrarDialogoDeRepositorio(VincularRepositorioViewModel viewModel)
    {
        if (Dialogos.Mostrar(new VincularRepositorioWindow(viewModel))) _dados.Recarregar();
    }
}
