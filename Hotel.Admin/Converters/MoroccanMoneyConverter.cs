using System.Globalization;
using System.Windows.Data;
using Hotel.Data.Services;

namespace Hotel.Admin.Converters;

public sealed class MoroccanMoneyConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is decimal amount ? MoroccanMoney.Format(amount) : "—";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
