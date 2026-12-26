using DataPilot.Core;

namespace DataPilot.Tests.Core;

public class AgentesTests
{
    [Fact]
    public void Todo_agente_tem_ficha() => Assert.Equal(Enum.GetValues<Agente>(), Agentes.Todos.Order());

    [Fact]
    public void Nome_no_arquivo_volta_ao_mesmo_agente() => Assert.All(Agentes.Todos, a =>
    {
        Assert.True(Agentes.TentarLer(Agentes.NoArquivo(a), out var lido));
        Assert.Equal(a, lido);
    });

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Claude")]
    [InlineData("outro")]
    public void Agente_desconhecido_nao_e_lido(string? texto) => Assert.False(Agentes.TentarLer(texto, out _));
}
