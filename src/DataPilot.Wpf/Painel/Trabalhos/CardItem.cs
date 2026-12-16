using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Painel.LinhaDeSessao;
using DataPilot.Wpf.Painel.Visao;

namespace DataPilot.Wpf.Painel.Trabalhos;

public sealed partial class CardItem : ObservableObject
{
    private readonly TrabalhosViewModel _trabalhos;
    private readonly AcoesDeSessao _acoes;
    private Demanda? _demanda;

    public string Pasta { get; }
    public string NomePasta => TextoExibicao.NomePasta(Pasta);
    public string DemandaId { get; private set; } = "";
    public ObservableCollection<SessaoItem> Sessoes { get; } = [];
    public ObservableCollection<LancamentoItem> Lancamentos { get; } = [];

    public IRelayCommand NovaSessaoCommand { get; }
    public IRelayCommand RemoverRepositorioCommand { get; }

    internal CardItem(string pasta, TrabalhosViewModel trabalhos)
    {
        Pasta = pasta;
        _trabalhos = trabalhos;
        _acoes = trabalhos.Sessoes;
        NovaSessaoCommand = new AsyncRelayCommand(() => _acoes.NovaNoRepositorio(_demanda!, Pasta));
        RemoverRepositorioCommand = new RelayCommand(() => _trabalhos.RemoverRepositorio(this));
    }

    [ObservableProperty] private bool _vazio;
    [ObservableProperty] private bool _podeNovaSessao;

    public void Atualizar(CardNaVisao card, Demanda demanda)
    {
        _demanda = demanda;
        DemandaId = demanda.Id;
        PodeNovaSessao = !demanda.Arquivada;
        Vazio = card.Sessoes.Count == 0 && card.Lancamentos.Count == 0;
        SincronizacaoColecao.Sincronizar(Sessoes, card.Sessoes, s => s.SessionId, s => s.Registrada.SessionId, s => new SessaoItem(s.Registrada.SessionId, _acoes), (item, dado) => item.Atualizar(dado));
        SincronizacaoColecao.Sincronizar(Lancamentos, card.Lancamentos, l => l.Id, l => l.Lancamento.Id, l => new LancamentoItem(l.Lancamento.Id, _acoes), (item, dado) => item.Atualizar(dado));
    }
}
