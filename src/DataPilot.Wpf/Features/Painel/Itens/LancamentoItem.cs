using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core;
using DataPilot.Wpf.Features.Painel.Visao;

namespace DataPilot.Wpf.Features.Painel.Itens;

public sealed partial class LancamentoItem : ObservableObject
{
    public string Id { get; }

    [ObservableProperty] private string _agente = "";
    [ObservableProperty] private string _rotulo = "";
    [ObservableProperty] private string _pasta = "";
    [ObservableProperty] private bool _emSessoes;
    [ObservableProperty] private string _tempo = "";
    [ObservableProperty] private bool _terminalAberto;

    public IRelayCommand AbrirCommand { get; }
    public IRelayCommand CancelarCommand { get; }

    private readonly PainelViewModel _painel;

    internal LancamentoItem(string id, PainelViewModel painel)
    {
        Id = id;
        _painel = painel;
        AbrirCommand = new AsyncRelayCommand(() => _painel.AbrirLancamento(this));
        CancelarCommand = new RelayCommand(() => _painel.CancelarLancamento(this));
    }

    public void Atualizar(LancamentoNaVisao v, string pasta, bool emSessoes)
    {
        var l = v.Lancamento;
        Agente = Agentes.Nome(l.Agente);
        Rotulo = l.Rotulo is null ? "" : TextoExibicao.Limpar(l.Rotulo);
        Pasta = TextoExibicao.NomePasta(pasta);
        EmSessoes = emSessoes;
        Tempo = v.Tempo.Length == 0 ? "—" : v.Tempo;
        TerminalAberto = v.TerminalAberto;
    }
}
