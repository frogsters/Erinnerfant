using System.Globalization;
using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Controls;

/// <summary>
/// Turns a <see cref="SimonPad"/> into its theme-independent, high-contrast color of "Klangfolge" (issue #46): a calm,
/// saturated color at rest and a much brighter one while the pad lights up (converter parameter <c>Lit</c>).
/// </summary>
public sealed class SimonPadColorConverter : IValueConverter
{
    /// <summary>The converter parameter of the lit color.</summary>
    public const string LitParameter = "Lit";

    /// <summary>Gets the color of a pad at rest or while it lights up.</summary>
    public static Color ToColor(SimonPad pad, bool isLit) => (pad, isLit) switch
    {
        (SimonPad.Red, false) => Color.FromArgb("#C62828"),
        (SimonPad.Red, true) => Color.FromArgb("#FF8A80"),
        (SimonPad.Blue, false) => Color.FromArgb("#1565C0"),
        (SimonPad.Blue, true) => Color.FromArgb("#82B1FF"),
        (SimonPad.Yellow, false) => Color.FromArgb("#F9A825"),
        (SimonPad.Yellow, true) => Color.FromArgb("#FFF59D"),
        (SimonPad.Green, false) => Color.FromArgb("#2E7D32"),
        (SimonPad.Green, true) => Color.FromArgb("#B9F6CA"),
        _ => Colors.Transparent
    };

    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is SimonPad pad ? ToColor(pad, LitParameter.Equals(parameter as string, StringComparison.Ordinal)) : Colors.Transparent;

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
