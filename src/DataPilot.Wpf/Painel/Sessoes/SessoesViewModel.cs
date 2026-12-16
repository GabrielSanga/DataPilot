using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Painel.LinhaDeSessao;
using DataPilot.Wpf.Painel.Visao;

namespace DataPilot.Wpf.Painel.Sessoes;

public sealed partial class SessoesViewModel : ObservableObject
{
    public ObservableCollection<SessaoItem> Itens { get; } = [];
    public ObservableCollection<LancamentoItem> Lancamentos { get; } = [];

    [ObservableProperty] private string _resumo = "";
    [ObservableProperty] private int _quantidade;
    [ObservableProperty] private bool _terminalAberto;
    [ObservableProperty] private bool _semSessoes;
    [ObservableProperty] private bool _semSessoesNoFiltro;
    [ObservableProperty] private string _filtroRotulo = "";
    [ObservableProperty] private bool _mostrarAntigas;

    public IRelayCommand NovaSessaoCommand { get; }

    private readonly DadosDoPainel _dados;
    private readonly AcoesDeSessao _acoes;
    private EntradaSessoes _todas = EntradaSessoes.Vazia;

    internal SessoesViewModel(DadosDoPainel dados, AcoesDeSessao acoes)
    {
        _dados = dados;
        _acoes = acoes;
        NovaSessaoCommand = new AsyncRelayCommand(_acoes.NovaEmSessoes);
    }

    partial void OnFiltroRotuloChanged(string value) => Filtrar();

    partial void OnMostrarAntigasChanged(bool value) => _dados.Avisar();

    public void Atualizar(EntradaSessoes todas)
    {
        _todas = todas;
        Resumo = TextoExibicao.Quantidade(todas.Quantidade, "sessão", "sessões", "nenhuma");
        Quantidade = todas.Quantidade;
        TerminalAberto = todas.TerminalAberto;
        SemSessoes = todas.Quantidade == 0 && todas.Lancamentos.Count == 0;
        Filtrar();
    }

    private void Filtrar()
    {
        var e = FiltroSessoes.Aplicar(_todas, FiltroRotulo);
        SemSessoesNoFiltro = !SemSessoes && e.Quantidade == 0 && e.Lancamentos.Count == 0;
        var linhas = e.Registradas.Select(r => new LinhaSessoes(r.Registrada.SessionId, r, null)).Concat(e.NaoRegistradas.Select(n => new LinhaSessoes(n.Sessao.SessionId, null, n))).ToList();
        linhas.Sort((a, b) => RegrasExibicao.ComparaSessoes((a.Inicio, a.Id), (b.Inicio, b.Id)));
        SincronizacaoColecao.Sincronizar(Itens, linhas, s => s.SessionId, l => l.Id, l => new SessaoItem(l.Id, _acoes), (item, l) =>
            {
                if (l.Registrada is { } r) item.Atualizar(r);
                else item.AtualizarNaoRegistrada(l.NaoRegistrada!);
            });
        SincronizacaoColecao.Sincronizar(Lancamentos, e.Lancamentos, l => l.Id, l => l.Lancamento.Lancamento.Id, l => new LancamentoItem(l.Lancamento.Lancamento.Id, _acoes), (item, l) => item.Atualizar(l.Lancamento));
    }

    private sealed record LinhaSessoes(string Id, SessaoNaVisao? Registrada, SessaoExibida? NaoRegistrada)
    {
        public DateTimeOffset Inicio => Registrada?.Registrada.CriadaEm ?? NaoRegistrada!.Sessao.ArquivoCriadoEm;
    }
}
