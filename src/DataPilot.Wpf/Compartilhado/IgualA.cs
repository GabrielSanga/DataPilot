using System.Windows.Data;

namespace DataPilot.Wpf.Compartilhado;

public sealed class IgualA : IValueConverter
{
    public static readonly IgualA Instancia = new();

    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) => Equals(value, parameter);

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
}
