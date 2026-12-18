using System.Globalization;

namespace Erinnerfant.Controls;

/// <summary>
/// Turns a hex color string such as <c>#1D5BBF</c> into a <see cref="Color"/>, so preview models can stay free of the UI
/// framework (issue #126). Unknown values become transparent.
/// </summary>
public sealed class HexColorConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string hex && Color.TryParse(hex, out var color) ? color : Colors.Transparent;

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
