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
    public const string ChaveSessoes = "\u0001sessoes";

    public string Chave { get; }
    public bool EhSessoes { get; }
    public Demanda? Demanda { get; private set; }

    public ObservableCollection<CardItem> Cards { get; } = [];
    public ObservableCollection<SessaoItem> Sessoes { get; } = [];
    public ObservableCollection<LancamentoItem> LancamentosSessoes { get; } = [];

    [ObservableProperty] private string _titulo = "";
    [ObservableProperty] private string _resumo = "";
    [ObservableProperty] private bool _terminalAberto;
    [ObservableProperty] private bool _arquivada;
    [ObservableProperty] private bool _semRepositorios;
    [ObservableProperty] private bool _semSessoes;
    [ObservableProperty] private bool _semSessoesNoFiltro;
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
    public IRelayCommand NovaSessaoCommand { get; }

    private readonly PainelViewModel _painel;

    internal DemandaItem(string chave, bool sessoes, PainelViewModel painel)
    {
        Chave = chave;
        EhSessoes = sessoes;
        _painel = painel;
        EditarCommand = new RelayCommand(() => _painel.EditarDemanda(this));
        ArquivarCommand = new RelayCommand(() => _painel.ArquivarDemanda(this));
        DesarquivarCommand = new RelayCommand(() => _painel.DesarquivarDemanda(this));
        DeletarCommand = new RelayCommand(() => _painel.DeletarDemanda(this));
        VincularCommand = new RelayCommand(() => _painel.VincularRepositorio(this));
        NovaSessaoCommand = new AsyncRelayCommand(() => _painel.NovaSessaoEmSessoes(this));
    }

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

        SincronizacaoColecao.Sincronizar(Cards, v.Cards, c => c.Pasta, c => c.Pasta, c => new CardItem(c.Pasta, _painel), (item, dado) => item.Atualizar(dado, d));
    }

    public void AtualizarSessoes(EntradaSessoes todas, string filtroRotulo)
    {
        Titulo = "Sessões";
        Resumo = RegrasExibicao.Quantidade(todas.Quantidade, "sessão", "sessões", "nenhuma");
        TerminalAberto = todas.TerminalAberto;
        SemSessoes = todas.Quantidade == 0 && todas.Lancamentos.Count == 0;

        var e = FiltroSessoes.Aplicar(todas, filtroRotulo);
        SemSessoesNoFiltro = !SemSessoes && e.Quantidade == 0 && e.Lancamentos.Count == 0;
        var linhas = e.Registradas.Select(r => new LinhaSessoes(r.Registrada.SessionId, r, null)).Concat(e.NaoRegistradas.Select(n => new LinhaSessoes(n.Sessao.SessionId, null, n))).ToList();
        linhas.Sort((a, b) => RegrasExibicao.ComparaSessoes((a.Inicio, a.Id), (b.Inicio, b.Id)));
        SincronizacaoColecao.Sincronizar(Sessoes, linhas, s => s.SessionId, l => l.Id, l => new SessaoItem(l.Id, _painel), (item, l) =>
            {
                if (l.Registrada is { } r) item.Atualizar(r, emSessoes: true);
                else item.AtualizarNaoRegistrada(l.NaoRegistrada!);
            });
        SincronizacaoColecao.Sincronizar(LancamentosSessoes, e.Lancamentos, l => l.Id, l => l.Lancamento.Lancamento.Id, l => new LancamentoItem(l.Lancamento.Lancamento.Id, _painel), (item, l) => item.Atualizar(l.Lancamento, l.Pasta, emSessoes: true));
    }

    private sealed record LinhaSessoes(string Id, SessaoNaVisao? Registrada, SessaoExibida? NaoRegistrada)
    {
        public DateTimeOffset Inicio => Registrada?.Registrada.CriadaEm ?? NaoRegistrada!.Sessao.ArquivoCriadoEm;
    }

    public void AplicarProgresso(IReadOnlyDictionary<string, ProgressoRepositorio> progresso)
    {
        foreach (var card in Cards)
            card.AplicarProgresso(progresso.TryGetValue(card.Pasta, out var p) ? p : null);
    }
}
