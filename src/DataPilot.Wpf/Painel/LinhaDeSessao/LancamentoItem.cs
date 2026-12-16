using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core;
using DataPilot.Wpf.Painel.Visao;

namespace DataPilot.Wpf.Painel.LinhaDeSessao;

public sealed partial class LancamentoItem : ObservableObject
{
    private readonly AcoesDeSessao _acoes;

    public string Id { get; }

    internal LancamentoItem(string id, AcoesDeSessao acoes)
    {
        Id = id;
        _acoes = acoes;
    }

    [ObservableProperty] private string _agente = "";
    [ObservableProperty] private string _rotulo = "";
    [ObservableProperty] private bool _terminalAberto;

    public void Atualizar(LancamentoNaVisao v)
    {
        var l = v.Lancamento;
        Agente = Agentes.Nome(l.Agente);
        Rotulo = l.Rotulo is null ? "" : TextoExibicao.Limpar(l.Rotulo);
        TerminalAberto = v.TerminalAberto;
    }

    [RelayCommand]
    private Task Abrir() => _acoes.AbrirLancamento(this);

    [RelayCommand]
    private void Cancelar() => _acoes.CancelarLancamento(this);
}
