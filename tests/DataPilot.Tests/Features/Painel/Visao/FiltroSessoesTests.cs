using DataPilot.Core;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Features.Painel.Visao;

namespace DataPilot.Tests.Features.Painel.Visao;

public class FiltroSessoesTests
{
    private static SessaoNaVisao Reg(string id, string? rotulo) => new(new SessaoRegistrada(Agente.Claude, id, "Faturamento", rotulo, Fabrica.Agora, "sem-demanda"), null, false, "agora");

    private static LancamentoEmSessoes Lanc(string id, string? rotulo) => new("Faturamento", new LancamentoNaVisao(new LancamentoPendente(id, Agente.Codex, Fabrica.Agora, rotulo), "agora"));

    private static readonly EntradaSessoes Entrada = new([Reg("a", "Implementação"), Reg("b", "revisão"), Reg("c", null)], [Lanc("l1", "ajuste implementacao"), Lanc("l2", null)], [new SessaoExibida(Fabrica.Sessao(TimeSpan.Zero, "d", Agente.Codex), false, "agora")]);

    // Sessões não registradas nunca casam, então só os ids das registradas e dos lançamentos entram.
    private static string[] Ids(string? filtro)
    {
        var e = FiltroSessoes.Aplicar(Entrada, filtro);
        Assert.Empty(e.NaoRegistradas);
        return [.. e.Registradas.Select(s => s.Registrada.SessionId), .. e.Lancamentos.Select(l => l.Lancamento.Lancamento.Id)];
    }

    [Fact]
    public void PeloRotulo_SemAcentoNemMaiusculas() => Assert.Equal(["a", "l1"], Ids("IMPLEMENTACAO"));

    [Fact]
    public void ParteDoRotulo() => Assert.Equal(["b"], Ids("vis"));

    [Fact]
    public void NadaCasa() => Assert.Empty(Ids("inexistente"));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void FiltroVazio_MostraTudo(string? filtro) => Assert.Same(Entrada, FiltroSessoes.Aplicar(Entrada, filtro));
}
