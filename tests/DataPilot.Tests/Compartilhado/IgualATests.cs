using System.Globalization;
using DataPilot.Wpf.Compartilhado;
using DataPilot.Wpf.Features.Painel;

namespace DataPilot.Tests.Compartilhado;

public class IgualATests
{
    [Theory]
    [InlineData(Secao.Trabalhos, true)]
    [InlineData(Secao.Agentes, false)]
    [InlineData(null, false)]
    public void Compara_o_valor_com_o_parametro(Secao? valor, bool esperado) =>
        Assert.Equal(esperado, IgualA.Instancia.Convert(valor!, typeof(bool), Secao.Trabalhos, CultureInfo.InvariantCulture));
}
