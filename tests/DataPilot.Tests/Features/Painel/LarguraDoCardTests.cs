using System.Globalization;
using DataPilot.Wpf.Features.Painel;

namespace DataPilot.Tests.Features.Painel;

public class LarguraDoCardTests
{
    [Theory]
    [InlineData(1079, 1079)]
    [InlineData(1080, 540)]
    [InlineData(1081, 540)]
    public void Duas_colunas_a_partir_de_1080(double area, double card) => Assert.Equal(card, LarguraDoCard.Instancia.Convert(area, typeof(double), null!, CultureInfo.InvariantCulture));
}
