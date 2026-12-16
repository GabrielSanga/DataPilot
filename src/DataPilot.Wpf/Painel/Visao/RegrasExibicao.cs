using DataPilot.Core;

namespace DataPilot.Wpf.Painel.Visao;

public static class RegrasExibicao
{
    private static readonly TimeSpan IdadeSessaoAntiga = TimeSpan.FromDays(3);

    public static IReadOnlyList<SessaoExibida> Montar(IEnumerable<Sessao> sessoes, bool mostrarAntigas, TimeProvider relogio, IReadOnlySet<string>? abertas = null)
    {
        var lista = new List<SessaoExibida>();
        foreach (var s in sessoes)
        {
            var aberta = abertas?.Contains(s.SessionId) == true;
            if (!mostrarAntigas && !aberta && EhAntiga(s.ArquivoCriadoEm, relogio)) continue;
            lista.Add(new SessaoExibida(s, aberta));
        }
        lista.Sort((a, b) => ComparaSessoes((a.Sessao.ArquivoCriadoEm, a.Sessao.SessionId), (b.Sessao.ArquivoCriadoEm, b.Sessao.SessionId)));
        return lista;
    }

    public static bool EhAntiga(DateTimeOffset inicio, TimeProvider relogio) => relogio.GetUtcNow() - inicio > IdadeSessaoAntiga;

    public static int ComparaSessoes((DateTimeOffset Inicio, string Id) a, (DateTimeOffset Inicio, string Id) b)
    {
        var c = b.Inicio.CompareTo(a.Inicio);
        return c != 0 ? c : string.CompareOrdinal(a.Id, b.Id);
    }
}

public sealed record SessaoExibida(Sessao Sessao, bool TerminalAberto);
