using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core;
using DataPilot.Wpf.Painel.Visao;

namespace DataPilot.Wpf.Painel.LinhaDeSessao;

public sealed partial class LancamentoItem : ObservableObject
{
    public string Id { get; }

    [ObservableProperty] private string _agente = "";
    [ObservableProperty] private string _rotulo = "";
    [ObservableProperty] private string _tempo = "";
    [ObservableProperty] private bool _terminalAberto;

    public IRelayCommand AbrirCommand { get; }
    public IRelayCommand CancelarCommand { get; }

    private readonly AcoesDeSessao _acoes;

    internal LancamentoItem(string id, AcoesDeSessao acoes)
    {
        Id = id;
        _acoes = acoes;
        AbrirCommand = new AsyncRelayCommand(() => _acoes.AbrirLancamento(this));
        CancelarCommand = new RelayCommand(() => _acoes.CancelarLancamento(this));
    }

    public void Atualizar(LancamentoNaVisao v)
    {
        var l = v.Lancamento;
        Agente = Agentes.Nome(l.Agente);
        Rotulo = l.Rotulo is null ? "" : TextoExibicao.Limpar(l.Rotulo);
        Tempo = v.Tempo.Length == 0 ? "—" : v.Tempo;
        TerminalAberto = v.TerminalAberto;
    }
}
