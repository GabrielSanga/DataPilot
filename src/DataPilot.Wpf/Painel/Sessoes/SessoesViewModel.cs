using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataPilot.Core;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Painel.LinhaDeSessao;
using DataPilot.Wpf.Painel.Visao;

namespace DataPilot.Wpf.Painel.Itens;

public sealed partial class SessoesItem : ObservableObject
{
    public ObservableCollection<SessaoItem> Itens { get; } = [];
    public ObservableCollection<LancamentoItem> Lancamentos { get; } = [];

    [ObservableProperty] private string _resumo = "";
    [ObservableProperty] private int _quantidade;
    [ObservableProperty] private bool _terminalAberto;
    [ObservableProperty] private bool _semSessoes;
    [ObservableProperty] private bool _semSessoesNoFiltro;

    public IRelayCommand NovaSessaoCommand { get; }

    private readonly AcoesDeSessao _acoes;

    internal SessoesItem(AcoesDeSessao acoes)
    {
        _acoes = acoes;
        NovaSessaoCommand = new AsyncRelayCommand(_acoes.NovaEmSessoes);
    }

    public void Atualizar(EntradaSessoes todas, string filtroRotulo)
    {
        Resumo = TextoExibicao.Quantidade(todas.Quantidade, "sessão", "sessões", "nenhuma");
        Quantidade = todas.Quantidade;
        TerminalAberto = todas.TerminalAberto;
        SemSessoes = todas.Quantidade == 0 && todas.Lancamentos.Count == 0;

        var e = FiltroSessoes.Aplicar(todas, filtroRotulo);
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
