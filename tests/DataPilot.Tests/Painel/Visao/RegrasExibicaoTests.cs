using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Painel.Visao;

namespace DataPilot.Tests.Painel.Visao;

public class RegrasExibicaoTests
{
    private static readonly RelogioFalso Relogio = new(Fabrica.Agora);

    [Fact]
    public void Ordem_MaisRecentePrimeiro_EmpateQuebradoPeloId()
    {
        var sessoes = new[]
        {
            Fabrica.Sessao(TimeSpan.FromHours(3), "velha"),
            Fabrica.Sessao(TimeSpan.FromMinutes(1), "b"),
            Fabrica.Sessao(TimeSpan.FromHours(1), "meio"),
            Fabrica.Sessao(TimeSpan.FromMinutes(1), "a"),
        };
        var ids = RegrasExibicao.Montar(sessoes, false, Relogio).Select(v => v.Sessao.SessionId).ToArray();
        Assert.Equal(["a", "b", "meio", "velha"], ids);
    }

    [Fact]
    public void TerminalAberto_VemDoConjuntoDeAbertas_SemDiferenciarCaixa()
    {
        var v = RegrasExibicao.Montar([Fabrica.Sessao(TimeSpan.Zero, "a"), Fabrica.Sessao(TimeSpan.Zero, "b")], false, Relogio, new HashSet<string>(["A"], StringComparer.OrdinalIgnoreCase));
        Assert.True(v.Single(s => s.Sessao.SessionId == "a").TerminalAberto);
        Assert.False(v.Single(s => s.Sessao.SessionId == "b").TerminalAberto);
    }

    [Fact]
    public void Ha7Dias_OcultaPorPadrao_ApareceComOpcao()
    {
        var s = new[] { Fabrica.Sessao(TimeSpan.FromDays(7)) };
        Assert.Empty(RegrasExibicao.Montar(s, false, Relogio));
        Assert.Single(RegrasExibicao.Montar(s, true, Relogio));
    }

    [Fact]
    public void Antiga_ComTerminalAberto_Aparece() => Assert.True(Assert.Single(RegrasExibicao.Montar([Fabrica.Sessao(TimeSpan.FromDays(7))], false, Relogio, new HashSet<string>(["s1"]))).TerminalAberto);

    [Fact]
    public void LimiteExatoDe3Dias_AindaAparece_UmSegundoAlemSome()
    {
        Assert.Single(RegrasExibicao.Montar([Fabrica.Sessao(TimeSpan.FromDays(3))], false, Relogio));
        Assert.Empty(RegrasExibicao.Montar([Fabrica.Sessao(TimeSpan.FromDays(3).Add(TimeSpan.FromSeconds(1)))], false, Relogio));
    }
}
