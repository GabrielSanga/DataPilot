using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Painel.LinhaDeSessao;
using DataPilot.Wpf.Painel.Visao;
using DataPilot.Wpf.Features.ProgressoOpenspec;

namespace DataPilot.Wpf.Painel.Trabalhos;

public sealed partial class CardItem : ObservableObject
{
    public string Pasta { get; }
    public string NomePasta => TextoExibicao.NomePasta(Pasta);
    public string DemandaId { get; private set; } = "";
    public ObservableCollection<SessaoItem> Sessoes { get; } = [];
    public ObservableCollection<LancamentoItem> Lancamentos { get; } = [];

    [ObservableProperty] private bool _vazio;

    [ObservableProperty] private string _change = "";
    [ObservableProperty] private bool _temChange;
    [ObservableProperty] private string _progressoTexto = "";
    [ObservableProperty] private bool _temProgresso;
    [ObservableProperty] private bool _temBarra;
    [ObservableProperty] private double _progressoFracao;

    [ObservableProperty] private bool _podeNovaSessao;
    public IRelayCommand NovaSessaoCommand { get; }
    public IRelayCommand TrocarChangeCommand { get; }
    public IRelayCommand RemoverRepositorioCommand { get; }

    private readonly TrabalhosViewModel _trabalhos;
    private readonly AcoesDeSessao _acoes;
    private Demanda? _demanda;

    internal CardItem(string pasta, TrabalhosViewModel trabalhos)
    {
        Pasta = pasta;
        _trabalhos = trabalhos;
        _acoes = trabalhos.Sessoes;
        NovaSessaoCommand = new AsyncRelayCommand(() => _acoes.NovaNoRepositorio(_demanda!, Pasta));
        TrocarChangeCommand = new RelayCommand(() => _trabalhos.TrocarChange(this));
        RemoverRepositorioCommand = new RelayCommand(() => _trabalhos.RemoverRepositorio(this));
    }

    public void Atualizar(CardNaVisao card, Demanda demanda)
    {
        _demanda = demanda;
        DemandaId = demanda.Id;
        PodeNovaSessao = !demanda.Arquivada;
        Vazio = card.Sessoes.Count == 0 && card.Lancamentos.Count == 0;
        var repo = demanda.Repositorios.FirstOrDefault(r => string.Equals(r.Pasta, card.Pasta, StringComparison.OrdinalIgnoreCase));
        Change = repo?.OpenspecChange is null ? "" : TextoExibicao.Limpar(repo.OpenspecChange);
        TemChange = Change.Length > 0;
        if (!TemChange) AplicarProgresso(null);
        SincronizacaoColecao.Sincronizar(Sessoes, card.Sessoes, s => s.SessionId, s => s.Registrada.SessionId, s => new SessaoItem(s.Registrada.SessionId, _acoes), (item, dado) => item.Atualizar(dado));
        SincronizacaoColecao.Sincronizar(Lancamentos, card.Lancamentos, l => l.Id, l => l.Lancamento.Id, l => new LancamentoItem(l.Lancamento.Id, _acoes), (item, dado) => item.Atualizar(dado));
    }

    public void AplicarProgresso(ProgressoRepositorio? p)
    {
        ProgressoTexto = p?.Texto ?? "";
        TemProgresso = ProgressoTexto.Length > 0;
        TemBarra = p?.Estado == EstadoRepositorio.Lido;
        ProgressoFracao = p?.Fracao ?? 0;
    }
}
