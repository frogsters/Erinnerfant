using System.Globalization;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.Controls;

/// <summary>
/// Binding converter for the name labels of the contact and app tiles (issue #62): glues the characters of every word
/// together so Android never breaks a word in the middle, see <see cref="TileLabelText"/>.
/// </summary>
public sealed class TileLabelTextConverter : IValueConverter
{
    /// <inheritdoc />
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string text ? TileLabelText.KeepWordsTogether(text) : value;

    /// <inheritdoc />
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
