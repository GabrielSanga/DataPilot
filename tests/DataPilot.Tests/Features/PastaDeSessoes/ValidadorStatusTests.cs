using DataPilot.Core;
using DataPilot.Tests.Helpers;
using DataPilot.Wpf.Features.PastaDeSessoes;

namespace DataPilot.Tests.Features.PastaDeSessoes;

public class ValidadorStatusTests
{
    private static bool Ler(string json, string nome, out Sessao? s) => ValidadorStatus.TentarLer(json, nome, Fabrica.Agora, out s);

    [Fact]
    public void ArquivoValido_GeraSessaoComOsCampos()
    {
        Assert.True(Ler(Fabrica.Json(), "s1", out var s));
        Assert.Equal(Agente.Claude, s!.Agente);
        Assert.Equal("s1", s.SessionId);
        Assert.Equal("/workspace/App", s.Cwd);
        Assert.Equal(Fabrica.Agora, s.ArquivoCriadoEm);
    }

    [Theory]
    [InlineData("nao e json")]
    [InlineData("")]
    [InlineData("[1,2]")]
    [InlineData("\"texto\"")]
    public void ConteudoQueNaoEObjetoJson_Descartado(string conteudo) => Assert.False(Ler(conteudo, "s1", out _));

    [Fact]
    public void ArquivoAntigoComStatus_AceitoIgnorandoOsCamposAMais() => Assert.True(Ler(Fabrica.Json(extra: ",\"status\":\"dormindo\",\"evento\":\"Stop\",\"atualizado\":\"ontem\""), "s1", out _));

    [Fact]
    public void AgenteDesconhecido_Descartado() => Assert.False(Ler(Fabrica.Json(agente: "gemini"), "s1", out _));

    [Fact]
    public void IdentificadorDiferenteDoNomeDoArquivo_Descartado() => Assert.False(Ler(Fabrica.Json(id: "s1"), "outro", out _));

    [Theory]
    [InlineData("../x")]
    [InlineData("a b")]
    public void IdentificadorForaDoPadrao_Descartado(string id) => Assert.False(Ler(Fabrica.Json(id: id), id, out _));

    [Fact]
    public void IdentificadorComMaisDe100Caracteres_Descartado()
    {
        var id = new string('a', 101);
        Assert.False(Ler(Fabrica.Json(id: id), id, out _));
    }

    [Theory]
    [InlineData("agente")]
    [InlineData("session_id")]
    [InlineData("cwd")]
    public void CampoObrigatorioAusente_Descartado(string campo)
    {
        var obj = System.Text.Json.Nodes.JsonNode.Parse(Fabrica.Json())!.AsObject();
        obj.Remove(campo);
        Assert.False(Ler(obj.ToJsonString(), "s1", out _));
    }

    [Theory]
    [InlineData(@"C:\\Fontes\\Faturamento")]
    [InlineData("workspace/Faturamento")]
    [InlineData("")]
    public void PastaDeTrabalhoDoWindows_OuSemBarraInicial_Descartada(string cwd) => Assert.False(Ler(Fabrica.Json(cwd: cwd), "s1", out _));

    [Fact]
    public void PastaDeTrabalhoQueNaoETexto_Descartada() => Assert.False(Ler(Fabrica.Json().Replace("\"/workspace/App\"", "7"), "s1", out _));

    [Fact]
    public void CampoAdicional_Ignorado() => Assert.True(Ler(Fabrica.Json(extra: ",\"novo\":{\"a\":1}"), "s1", out _));

    [Fact]
    public void Lancamento_LidoQuandoPresente()
    {
        Assert.True(Ler(Fabrica.Json(extra: $",\"lancamento\":\"{ApoioVinculoAutomatico.L1}\""), "s1", out var s));
        Assert.Equal(ApoioVinculoAutomatico.L1, s!.LancamentoId);
    }

    [Theory]
    [InlineData("")]
    [InlineData(",\"lancamento\":\"abc\"")]
    [InlineData(",\"lancamento\":7")]
    public void LancamentoAusenteOuInvalido_SessaoLidaSemEle(string extra)
    {
        Assert.True(Ler(Fabrica.Json(extra: extra), "s1", out var s));
        Assert.Null(s!.LancamentoId);
    }

    [Fact]
    public void JsonMuitoProfundo_Descartado()
    {
        var json = new string('[', 200) + new string(']', 200);
        Assert.False(Ler(json, "s1", out _));
    }
}
