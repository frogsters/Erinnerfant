using Erinnerfant.Models;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// One horizontal row of rendered start-page widgets (either one full-width widget or two paired small widgets).
/// </summary>
/// <typeparam name="T">Item type representing a widget instance or view model.</typeparam>
/// <param name="First">Primary (or sole) widget in the row.</param>
/// <param name="Second">Optional second small widget placed beside <paramref name="First"/>.</param>
public sealed record HomeWidgetLayoutRow<T>(T First, T? Second)
{
    /// <summary>Gets a value indicating whether two small widgets share this row side by side.</summary>
    public bool IsPaired => Second is not null;
}

/// <summary>
/// Arranges visible start-page widgets into responsive rows (issue #149):
/// two adjacent <see cref="HomeWidgetSize.Small"/> widgets share a row when <see cref="ResponsiveGridColumns.Widgets"/>
/// allows two columns (ExtraSmall, Small, Normal); a lone small widget stretches to full width, and Large/ExtraLarge
/// text sizes always use one full-width column.
/// </summary>
public static class HomeWidgetRowLayout
{
    /// <summary>Groups <paramref name="items"/> into rows for <paramref name="textScale"/>.</summary>
    public static IReadOnlyList<HomeWidgetLayoutRow<T>> Arrange<T>(
        IReadOnlyList<T> items,
        Func<T, HomeWidgetSize> getSize,
        TextScale textScale)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(getSize);

        var allowPairing = textScale is not (TextScale.Large or TextScale.ExtraLarge) && ResponsiveGridColumns.Widgets.GetColumns(textScale) >= 2;
        var rows = new List<HomeWidgetLayoutRow<T>>();
        var i = 0;
        while (i < items.Count)
        {
            var current = items[i];
            if (allowPairing
                && getSize(current) == HomeWidgetSize.Small
                && i + 1 < items.Count
                && getSize(items[i + 1]) == HomeWidgetSize.Small)
            {
                rows.Add(new HomeWidgetLayoutRow<T>(current, items[i + 1]));
                i += 2;
                continue;
            }

            rows.Add(new HomeWidgetLayoutRow<T>(current, default));
            i++;
        }

        return rows;
    }
}
