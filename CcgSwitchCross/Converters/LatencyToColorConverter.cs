using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace CcgSwitchCross.Converters;

public class LatencyToColorConverter : IValueConverter
{
    public static readonly LatencyToColorConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not double ms) return Brushes.Gray;
        if (ms < 500) return Brushes.Green;
        if (ms < 1500) return Brushes.Orange;
        return Brushes.Red;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
