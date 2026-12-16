using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Painel.Visao;

namespace DataPilot.Wpf.Painel.Trabalhos;

public sealed partial class DemandaItem : ObservableObject
{
    private readonly TrabalhosViewModel _trabalhos;

    public string Chave { get; }
    public Demanda? Demanda { get; private set; }
    public ObservableCollection<CardItem> Cards { get; } = [];

    internal DemandaItem(string chave, TrabalhosViewModel trabalhos)
    {
        Chave = chave;
        _trabalhos = trabalhos;
    }

    [ObservableProperty] private string _titulo = "";
    [ObservableProperty] private string _resumo = "";
    [ObservableProperty] private bool _terminalAberto;
    [ObservableProperty] private bool _arquivada;
    [ObservableProperty] private bool _semRepositorios;

    [ObservableProperty] private bool _podeEditar;
    [ObservableProperty] private bool _podeArquivar;
    [ObservableProperty] private bool _podeDesarquivar;
    [ObservableProperty] private bool _podeDeletar;
    [ObservableProperty] private bool _podeVincular;

    public void Atualizar(DemandaNaVisao v)
    {
        var d = v.Demanda;
        Demanda = d;
        Titulo = TextoExibicao.Limpar(d.Titulo);
        Resumo = v.Resumo + (d.Arquivada ? ", arquivado" : "");
        TerminalAberto = v.TerminalAberto;
        Arquivada = d.Arquivada;
        SemRepositorios = v.Cards.Count == 0;
        PodeEditar = RegrasDemanda.PodeEditar(d);
        PodeArquivar = RegrasDemanda.PodeArquivar(d);
        PodeDesarquivar = RegrasDemanda.PodeDesarquivar(d);
        PodeDeletar = RegrasDemanda.PodeDeletar(d);
        PodeVincular = RegrasDemanda.PodeVincularRepositorio(d);

        SincronizacaoColecao.Sincronizar(Cards, v.Cards, c => c.Pasta, c => c.Pasta, c => new CardItem(c.Pasta, _trabalhos), (item, dado) => item.Atualizar(dado, d));
    }

    // É o nome que o leitor de tela anuncia para o item da lista.
    public override string ToString() => Titulo;

    [RelayCommand]
    private void Editar() => _trabalhos.EditarDemanda(this);

    [RelayCommand]
    private void Arquivar() => _trabalhos.ArquivarDemanda(this);

    [RelayCommand]
    private void Desarquivar() => _trabalhos.DesarquivarDemanda(this);

    [RelayCommand]
    private void Deletar() => _trabalhos.DeletarDemanda(this);

    [RelayCommand]
    private void Vincular() => _trabalhos.VincularRepositorio(this);
}
