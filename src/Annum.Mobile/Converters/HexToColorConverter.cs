using System.Globalization;

namespace Annum.Mobile.Converters;

/// <summary>Converts a "#RRGGBB" string to a MAUI <see cref="Color"/> for bindings.</summary>
public sealed class HexToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string hex && !string.IsNullOrWhiteSpace(hex) ? Color.FromArgb(hex) : Colors.Gray;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is Color color ? color.ToArgbHex() : null;
}
