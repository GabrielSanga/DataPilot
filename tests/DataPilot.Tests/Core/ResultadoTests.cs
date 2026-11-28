using DataPilot.Core;

namespace DataPilot.Tests.Core;

public class ResultadoTests
{
    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public void Falha_exige_a_mensagem(string? erro)
    {
        Assert.ThrowsAny<ArgumentException>(() => Resultado.Falha(erro!));
        Assert.ThrowsAny<ArgumentException>(() => Resultado<string>.Falha(erro!));
    }
}
