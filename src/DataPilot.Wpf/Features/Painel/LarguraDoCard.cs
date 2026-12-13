using System.Globalization;
using System.Windows.Data;

namespace DataPilot.Wpf.Features.Painel;

public sealed class LarguraDoCard : IValueConverter
{
    public static readonly LarguraDoCard Instancia = new();

    // Arredonda para baixo: meio ponto a mais jogaria o segundo card para a linha de baixo.
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is double largura && largura >= 1080 ? Math.Floor(largura / 2) : value;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
