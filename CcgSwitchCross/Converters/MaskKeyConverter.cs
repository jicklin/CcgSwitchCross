using System.Globalization;
using Avalonia.Data.Converters;

namespace CcgSwitchCross.Converters;

public class MaskKeyConverter : IValueConverter
{
    public static readonly MaskKeyConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string key) return "****";
        if (key.Length <= 8) return "****";
        return $"{key[..4]}****{key[^4..]}";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
