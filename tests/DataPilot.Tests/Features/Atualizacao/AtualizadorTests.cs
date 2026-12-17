using DataPilot.Wpf.Features.Atualizacao;

namespace DataPilot.Tests.Features.Atualizacao;

public sealed class AtualizadorTests
{
    [Theory]
    [InlineData(null)]
    [InlineData(@"C:\pasta-que-nao-existe")]
    public async Task Sem_o_instalador_nao_ha_o_que_atualizar(string? pasta) => Assert.Null(await new Atualizador(pasta).Baixar());
}
