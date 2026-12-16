using System.Collections;
using System.Globalization;

namespace Erinnerfant.Controls;

/// <summary>
/// Binding converter for the labels to make a comma separated list 
/// </summary>
public sealed class StringListConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is IEnumerable items)
        {
            var stringList = items.Cast<object>()
                                  .Select(x => x?.ToString())
                                  .Where(x => !string.IsNullOrWhiteSpace(x));

            string separator = parameter as string ?? ", ";
            return string.Join(separator, stringList);
        }
        return string.Empty;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
