using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Features.Painel.Visao;

namespace DataPilot.Tests.Features.Painel.Visao;

public class RegrasExibicaoTests
{
    private static readonly RelogioFalso Relogio = new(Fabrica.Agora);

    [Fact]
    public void DataNoFuturo_TratadaComoAgora() => Assert.Equal(TimeSpan.Zero, RegrasExibicao.Idade(Fabrica.Agora.AddHours(5), Relogio));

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

    [Fact]
    public void Tempo_ContaDesdeOInicio() => Assert.Equal("2 h", Assert.Single(RegrasExibicao.Montar([Fabrica.Sessao(TimeSpan.FromHours(2))], false, Relogio)).Tempo);

    [Theory]
    [InlineData(0, "agora")]
    [InlineData(59, "agora")]
    [InlineData(60, "1 min")]
    [InlineData(2 * 60, "2 min")]
    [InlineData(59 * 60, "59 min")]
    [InlineData(3600, "1 h")]
    [InlineData(5 * 3600, "5 h")]
    [InlineData(86400, "1 d")]
    [InlineData(7 * 86400, "7 d")]
    public void TempoDecorrido(int segundos, string esperado) => Assert.Equal(esperado, RegrasExibicao.TempoDecorrido(TimeSpan.FromSeconds(segundos)));
}
