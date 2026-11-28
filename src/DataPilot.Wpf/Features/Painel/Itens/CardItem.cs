using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core.Display;
using DataPilot.Core.Models;
using DataPilot.Core.OpenSpec;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.Painel.Visao;
using DataPilot.Wpf.Features.Painel.ProgressoOpenspec;

namespace DataPilot.Wpf.Features.Painel.Itens;

using Demanda = Core.Models.Demanda;

/// <summary>Card de um repositório dentro de um trabalho. Chave: a pasta (única dentro do trabalho).</summary>
public sealed partial class CardItem : ObservableObject
{
    public string Pasta { get; }
    /// <summary>O que o cabeçalho mostra: o nome da pasta, mesmo quando o repositório é um caminho completo.</summary>
    public string NomePasta => TextoExibicao.NomePasta(Pasta);
    public string DemandaId { get; private set; } = "";
    public ObservableCollection<SessaoItem> Sessoes { get; } = [];
    public ObservableCollection<LancamentoItem> Lancamentos { get; } = [];

    [ObservableProperty] private bool _vazio;

    /// <summary>Change do OpenSpec deste repositório, própria ou herdada; vazio quando não há.</summary>
    [ObservableProperty] private string _change = "";
    [ObservableProperty] private bool _temChange;
    /// <summary>Progresso da change ("4 de 6") ou a indicação que o substitui; vazio quando não há o que mostrar.</summary>
    [ObservableProperty] private string _progressoTexto = "";
    [ObservableProperty] private bool _temProgresso;
    [ObservableProperty] private bool _temBarra;
    [ObservableProperty] private double _progressoFracao;

    [ObservableProperty] private bool _podeNovaSessao;
    public IRelayCommand NovaSessaoCommand { get; }
    public IRelayCommand TrocarChangeCommand { get; }
    public IRelayCommand RemoverRepositorioCommand { get; }

    private readonly PainelViewModel _painel;

    internal CardItem(string pasta, PainelViewModel painel)
    {
        Pasta = pasta;
        _painel = painel;
        NovaSessaoCommand = new AsyncRelayCommand(() => _painel.NovaSessao(this));
        TrocarChangeCommand = new RelayCommand(() => _painel.TrocarChange(this));
        RemoverRepositorioCommand = new RelayCommand(() => _painel.RemoverRepositorio(this));
    }

    public void Atualizar(CardNaVisao card, Demanda demanda)
    {
        DemandaId = demanda.Id;
        PodeNovaSessao = !demanda.Arquivada;
        Vazio = card.Sessoes.Count == 0 && card.Lancamentos.Count == 0;
        var repo = demanda.Repositorios.FirstOrDefault(r => string.Equals(r.Pasta, card.Pasta, StringComparison.OrdinalIgnoreCase));
        Change = repo?.OpenspecChange is null ? "" : TextoExibicao.Limpar(repo.OpenspecChange);
        TemChange = Change.Length > 0;
        if (!TemChange) AplicarProgresso(null);
        SincronizacaoColecao.Sincronizar(Sessoes, card.Sessoes,
            s => s.SessionId, s => s.Registrada.SessionId,
            s => new SessaoItem(s.Registrada.SessionId, _painel),
            (item, dado) => item.Atualizar(dado, emSessoes: false));
        SincronizacaoColecao.Sincronizar(Lancamentos, card.Lancamentos,
            l => l.Id, l => l.Lancamento.Id,
            l => new LancamentoItem(l.Lancamento.Id, _painel),
            (item, dado) => item.Atualizar(dado, card.Pasta, emSessoes: false));
    }

    /// <summary>Mostra o progresso da change deste repositório. Texto vem do Core, exibido como texto simples.</summary>
    public void AplicarProgresso(ProgressoRepositorio? p)
    {
        ProgressoTexto = p?.Texto ?? "";
        TemProgresso = ProgressoTexto.Length > 0;
        TemBarra = p?.Estado == EstadoRepositorio.Lido;
        ProgressoFracao = p?.Fracao ?? 0;
    }
}
