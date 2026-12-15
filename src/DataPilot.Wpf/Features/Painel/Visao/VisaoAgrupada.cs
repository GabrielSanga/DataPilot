using DataPilot.Core;

namespace DataPilot.Wpf.Features.Painel.Visao;

using Demanda = Core.Demanda;

public sealed record SessaoNaVisao(SessaoRegistrada Registrada, Sessao? Lida, bool TerminalAberto, string Tempo);

public sealed record LancamentoNaVisao(LancamentoPendente Lancamento, string Tempo, bool TerminalAberto = false);

public sealed record CardNaVisao(string Pasta, IReadOnlyList<SessaoNaVisao> Sessoes, IReadOnlyList<LancamentoNaVisao> Lancamentos)
{
    public CardNaVisao(string pasta, IReadOnlyList<SessaoNaVisao> sessoes) : this(pasta, sessoes, []) { }

    public bool TerminalAberto => Sessoes.Any(s => s.TerminalAberto) || Lancamentos.Any(l => l.TerminalAberto);
}

public sealed record DemandaNaVisao(Demanda Demanda, IReadOnlyList<CardNaVisao> Cards, int QuantidadeRepositorios, int QuantidadeSessoes, string Resumo, string Tempo)
{
    public bool TerminalAberto => Cards.Any(c => c.TerminalAberto);
}

public sealed record LancamentoEmSessoes(string Pasta, LancamentoNaVisao Lancamento);

public sealed record EntradaSessoes(IReadOnlyList<SessaoNaVisao> Registradas, IReadOnlyList<LancamentoEmSessoes> Lancamentos, IReadOnlyList<SessaoExibida> NaoRegistradas)
{
    public static EntradaSessoes Vazia { get; } = new([], [], []);

    public int Quantidade => Registradas.Count + NaoRegistradas.Count;

    public bool TerminalAberto => Registradas.Any(s => s.TerminalAberto) || Lancamentos.Any(l => l.Lancamento.TerminalAberto) || NaoRegistradas.Any(s => s.TerminalAberto);
}

public sealed record Visao(IReadOnlyList<DemandaNaVisao> Demandas, EntradaSessoes Sessoes);

public static class VisaoAgrupada
{
    public static Visao Montar(IReadOnlyList<Demanda> demandas, IEnumerable<Sessao> sessoesLidas, bool mostrarArquivadas, bool mostrarAntigas, TimeProvider relogio, IReadOnlyList<SessaoExcluida>? excluidas = null, IReadOnlySet<string>? abertas = null)
    {
        abertas ??= new HashSet<string>();
        var excluidasSet = new HashSet<(Agente, string)>((excluidas ?? []).Select(e => ChaveSessao.De(e.Agente, e.SessionId)));

        var lidas = new Dictionary<(Agente, string), Sessao>();
        foreach (var s in sessoesLidas)
        {
            var chave = ChaveSessao.De(s.Agente, s.SessionId);
            if (excluidasSet.Contains(chave)) continue;
            lidas.TryAdd(chave, s);
        }

        // Toda sessão registrada, de qualquer demanda (inclusive arquivada ou oculta), deixa de ser "não registrada".
        var registradas = new HashSet<(Agente, string)>();
        foreach (var d in demandas)
            foreach (var r in d.Repositorios)
                foreach (var s in r.Sessoes)
                    registradas.Add(ChaveSessao.De(s.Agente, s.SessionId));

        var naoRegistradas = RegrasExibicao.Montar(lidas.Where(p => !registradas.Contains(p.Key)).Select(p => p.Value), mostrarAntigas, relogio, abertas);

        var itens = new List<DemandaNaVisao>();
        var sessoes = EntradaSessoes.Vazia with { NaoRegistradas = naoRegistradas };
        foreach (var d in demandas)
        {
            if (RegrasDemanda.EhImplicita(d.Id))
            {
                sessoes = MontarSessoes(d, lidas, excluidasSet, naoRegistradas, relogio, abertas);
                continue;
            }
            if (d.Arquivada && !mostrarArquivadas) continue;
            itens.Add(MontarDemanda(d, lidas, excluidasSet, relogio, abertas));
        }
        return new Visao(Ordenar(itens), sessoes);
    }

    private static EntradaSessoes MontarSessoes(Demanda d, Dictionary<(Agente, string), Sessao> lidas, HashSet<(Agente, string)> excluidas, IReadOnlyList<SessaoExibida> naoRegistradas, TimeProvider relogio, IReadOnlySet<string> abertas)
    {
        var cards = MontarCards(d, lidas, excluidas, relogio, abertas);
        var registradas = cards.SelectMany(c => c.Sessoes).ToList();
        registradas.Sort((a, b) => RegrasExibicao.ComparaSessoes(Chave(a), Chave(b)));
        var lancamentos = cards.SelectMany(c => c.Lancamentos.Select(l => new LancamentoEmSessoes(c.Pasta, l))).OrderByDescending(x => x.Lancamento.Lancamento.CriadoEm).ThenBy(x => x.Lancamento.Lancamento.Id, StringComparer.Ordinal).ToList();
        return new EntradaSessoes(registradas, lancamentos, naoRegistradas);
    }

    private static DemandaNaVisao MontarDemanda(Demanda d, Dictionary<(Agente, string), Sessao> lidas, HashSet<(Agente, string)> excluidas, TimeProvider relogio, IReadOnlySet<string> abertas)
    {
        var cards = MontarCards(d, lidas, excluidas, relogio, abertas);
        var sessoes = cards.Sum(c => c.Sessoes.Count);
        var tempo = sessoes == 0 ? "" : RegrasExibicao.TempoDecorrido(RegrasExibicao.Idade(MaisRecente(cards), relogio));
        return new DemandaNaVisao(d, cards, cards.Count, sessoes, TextoResumo(cards.Count, sessoes), tempo);
    }

    public static string TextoResumo(int repositorios, int sessoes)
    {
        var r = RegrasExibicao.Quantidade(repositorios, "repositório", "repositórios", "nenhum");
        var s = RegrasExibicao.Quantidade(sessoes, "sessão", "sessões", "nenhuma");
        return $"{r}, {s}";
    }

    private static List<CardNaVisao> MontarCards(Demanda d, Dictionary<(Agente, string), Sessao> lidas, HashSet<(Agente, string)> excluidas, TimeProvider relogio, IReadOnlySet<string> abertas)
    {
        var cards = new List<CardNaVisao>();
        foreach (var repo in d.Repositorios)
        {
            var sessoes = new List<SessaoNaVisao>();
            foreach (var r in repo.Sessoes)
            {
                var chave = ChaveSessao.De(r.Agente, r.SessionId);
                if (excluidas.Contains(chave)) continue;
                sessoes.Add(new SessaoNaVisao(r, lidas.GetValueOrDefault(chave), abertas.Contains(r.SessionId), RegrasExibicao.TempoDecorrido(RegrasExibicao.Idade(r.CriadaEm, relogio))));
            }
            sessoes.Sort((a, b) => RegrasExibicao.ComparaSessoes(Chave(a), Chave(b)));
            cards.Add(new CardNaVisao(repo.Pasta, sessoes, MontarLancamentos(d, repo, relogio, abertas)));
        }
        return cards;
    }

    private static List<LancamentoNaVisao> MontarLancamentos(Demanda d, RepositorioCadastrado repo, TimeProvider relogio, IReadOnlySet<string> abertas)
    {
        var agora = relogio.GetUtcNow();
        return repo.Lancamentos.Where(l => RegrasDemanda.LancamentoValido(d, l, agora)).OrderByDescending(l => l.CriadoEm).ThenBy(l => l.Id, StringComparer.Ordinal).Select(l => new LancamentoNaVisao(l, RegrasExibicao.TempoDecorrido(RegrasExibicao.Idade(l.CriadoEm, relogio)), abertas.Contains(l.Id))).ToList();
    }

    private static (DateTimeOffset, string) Chave(SessaoNaVisao s) => (s.Registrada.CriadaEm, s.Registrada.SessionId);

    private static List<DemandaNaVisao> Ordenar(List<DemandaNaVisao> itens)
    {
        return itens.Select((d, i) => (d, i)).OrderBy(x => x.d.Demanda.Arquivada).ThenByDescending(x => MaisRecente(x.d.Cards)).ThenBy(x => x.i).Select(x => x.d).ToList();
    }

    private static DateTimeOffset MaisRecente(IEnumerable<CardNaVisao> cards) => cards.SelectMany(c => c.Sessoes).Select(s => s.Registrada.CriadaEm).DefaultIfEmpty(DateTimeOffset.MinValue).Max();
}
