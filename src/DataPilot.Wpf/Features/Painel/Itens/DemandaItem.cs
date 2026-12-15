using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.Painel.Visao;
using DataPilot.Wpf.Features.Painel.ProgressoOpenspec;

namespace DataPilot.Wpf.Features.Painel.Itens;

using Demanda = Core.Demanda;

public sealed partial class DemandaItem : ObservableObject
{
    public string Chave { get; }
    public Demanda? Demanda { get; private set; }

    public ObservableCollection<CardItem> Cards { get; } = [];

    [ObservableProperty] private string _titulo = "";
    [ObservableProperty] private string _resumo = "";
    [ObservableProperty] private string _tempo = "";
    [ObservableProperty] private bool _terminalAberto;
    [ObservableProperty] private bool _arquivada;
    [ObservableProperty] private bool _semRepositorios;
    [ObservableProperty] private bool _podeEditar;
    [ObservableProperty] private bool _podeArquivar;
    [ObservableProperty] private bool _podeDesarquivar;
    [ObservableProperty] private bool _podeDeletar;
    [ObservableProperty] private bool _podeVincular;

    public IRelayCommand EditarCommand { get; }
    public IRelayCommand ArquivarCommand { get; }
    public IRelayCommand DesarquivarCommand { get; }
    public IRelayCommand DeletarCommand { get; }
    public IRelayCommand VincularCommand { get; }

    private readonly PainelViewModel _painel;

    internal DemandaItem(string chave, PainelViewModel painel)
    {
        Chave = chave;
        _painel = painel;
        EditarCommand = new RelayCommand(() => _painel.EditarDemanda(this));
        ArquivarCommand = new RelayCommand(() => _painel.ArquivarDemanda(this));
        DesarquivarCommand = new RelayCommand(() => _painel.DesarquivarDemanda(this));
        DeletarCommand = new RelayCommand(() => _painel.DeletarDemanda(this));
        VincularCommand = new RelayCommand(() => _painel.VincularRepositorio(this));
    }

    // É o nome que o leitor de tela anuncia para o item da lista.
    public override string ToString() => Titulo;

    public void Atualizar(DemandaNaVisao v)
    {
        var d = v.Demanda;
        Demanda = d;
        Titulo = TextoExibicao.Limpar(d.Titulo);
        Resumo = v.Resumo + (d.Arquivada ? ", arquivado" : "");
        Tempo = v.Tempo;
        TerminalAberto = v.TerminalAberto;
        Arquivada = d.Arquivada;
        SemRepositorios = v.Cards.Count == 0;
        PodeEditar = RegrasDemanda.PodeEditar(d);
        PodeArquivar = RegrasDemanda.PodeArquivar(d);
        PodeDesarquivar = RegrasDemanda.PodeDesarquivar(d);
        PodeDeletar = RegrasDemanda.PodeDeletar(d);
        PodeVincular = RegrasDemanda.PodeVincularRepositorio(d);

        SincronizacaoColecao.Sincronizar(Cards, v.Cards, c => c.Pasta, c => c.Pasta, c => new CardItem(c.Pasta, _painel), (item, dado) => item.Atualizar(dado, d));
    }

    public void AplicarProgresso(IReadOnlyDictionary<string, ProgressoRepositorio> progresso)
    {
        foreach (var card in Cards)
            card.AplicarProgresso(progresso.TryGetValue(card.Pasta, out var p) ? p : null);
    }
}
