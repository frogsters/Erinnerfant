using System.Globalization;
using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Controls;

/// <summary>
/// Turns a <see cref="StroopColor"/> into the bright, theme-independent color of "Startampel" (issue #45): readable as
/// ink on the dark word screen and as the fill of the color buttons with dark text.
/// </summary>
public sealed class StroopInkColorConverter : IValueConverter
{
    /// <summary>Gets the display color of a Stroop color.</summary>
    public static Color ToColor(StroopColor color) => color switch
    {
        StroopColor.Red => Color.FromArgb("#FF5A4F"),
        StroopColor.Blue => Color.FromArgb("#4C9BFF"),
        StroopColor.Green => Color.FromArgb("#3FC46A"),
        StroopColor.Yellow => Color.FromArgb("#FFD23F"),
        _ => Colors.Transparent
    };

    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is StroopColor color ? ToColor(color) : Colors.Transparent;

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
