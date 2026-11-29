using System.Windows.Data;

namespace DataPilot.Wpf.Compartilhado;

public sealed class TodosVerdadeiros : IMultiValueConverter
{
    public static readonly TodosVerdadeiros Instancia = new();

    public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture) => values.All(v => v is true);

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
}
