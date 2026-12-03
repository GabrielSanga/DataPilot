using DataPilot.Wpf.Features.Painel.Visao;

namespace DataPilot.Tests.Features.Painel.Visao;

public class ResumoEstruturadoTests
{
    [Theory]
    [InlineData(2, 0, "2 repositórios, nenhuma sessão")]
    [InlineData(1, 1, "1 repositório, 1 sessão")]
    [InlineData(2, 3, "2 repositórios, 3 sessões")]
    [InlineData(0, 0, "nenhum repositório, nenhuma sessão")]
    public void TextoDaDemanda(int repositorios, int sessoes, string esperado) => Assert.Equal(esperado, VisaoAgrupada.TextoResumo(repositorios, sessoes));
}
