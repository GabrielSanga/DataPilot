using DataPilot.Core;

namespace DataPilot.Wpf.Features.Painel.Visao;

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
            lista.Add(new SessaoExibida(s, aberta, TempoDecorrido(Idade(s.ArquivoCriadoEm, relogio))));
        }
        lista.Sort((a, b) => ComparaSessoes((a.Sessao.ArquivoCriadoEm, a.Sessao.SessionId), (b.Sessao.ArquivoCriadoEm, b.Sessao.SessionId)));
        return lista;
    }

    public static bool EhAntiga(DateTimeOffset inicio, TimeProvider relogio) => Idade(inicio, relogio) > IdadeSessaoAntiga;

    public static TimeSpan Idade(DateTimeOffset inicio, TimeProvider relogio)
    {
        var idade = relogio.GetUtcNow() - inicio;
        return idade < TimeSpan.Zero ? TimeSpan.Zero : idade;
    }

    public static string TempoDecorrido(TimeSpan idade)
    {
        if (idade < TimeSpan.FromMinutes(1)) return "agora";
        if (idade < TimeSpan.FromHours(1)) return $"{(int)idade.TotalMinutes} min";
        if (idade < TimeSpan.FromDays(1)) return $"{(int)idade.TotalHours} h";
        return $"{(int)idade.TotalDays} d";
    }

    public static int ComparaSessoes((DateTimeOffset Inicio, string Id) a, (DateTimeOffset Inicio, string Id) b)
    {
        var c = b.Inicio.CompareTo(a.Inicio);
        return c != 0 ? c : string.CompareOrdinal(a.Id, b.Id);
    }

    public static string Quantidade(int n, string singular, string plural, string nenhum) => n switch { 0 => $"{nenhum} {singular}", 1 => $"1 {singular}", _ => $"{n} {plural}" };
}

public sealed record SessaoExibida(Sessao Sessao, bool TerminalAberto, string Tempo);
