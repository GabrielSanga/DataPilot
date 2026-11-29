using DataPilot.Wpf.Features.Terminais;

namespace DataPilot.Tests.Features.Terminais;

public class ColagemTests
{
    private static Colagem Observando(params string[] blocos)
    {
        var colagem = new Colagem();
        foreach (var bloco in blocos) colagem.Observar(bloco);
        return colagem;
    }

    [Fact]
    public void Tres_linhas_chegam_como_uma_colagem_quando_o_programa_pede() => Assert.Equal("\x1b[200~um\rdois\rtres\x1b[201~", Observando("oi\x1b[?2004h> ").Preparar("um\r\ndois\ntres"));

    [Fact]
    public void Sem_o_pedido_do_programa_o_texto_vai_sem_marcas() => Assert.Equal("um\rdois", Observando("oi").Preparar("um\r\ndois"));

    [Theory]
    [InlineData("\x1b[?2004h", "\x1b[?2004l")]
    [InlineData("a\x1b[?2004hb\x1b[?2004lc", "d")]
    public void Vale_o_ultimo_pedido(string primeiro, string segundo) => Assert.Equal("um", Observando(primeiro, segundo).Preparar("um"));

    [Fact]
    public void Pedido_partido_entre_blocos_vale() => Assert.StartsWith("\x1b[200~", Observando("x\x1b[?20", "0", "4h").Preparar("um"));

    [Theory]
    [InlineData("\x1b[86;47;22;1;8;1_")]
    [InlineData("a")]
    [InlineData("")]
    public void Teclas_nao_sao_alteradas(string tecla) => Assert.Equal(tecla, Observando("\x1b[?2004h").Preparar(tecla));

    [Fact]
    public void Texto_colado_nao_fecha_a_marca() => Assert.Equal("\x1b[200~a[201~rm\x1b[201~", Observando("\x1b[?2004h").Preparar("a\x1b[201~rm"));
}
