namespace Erinnerfant.ViewModels.HomeWidgets;

/// <summary>
/// One horizontal row of pure app-icon shortcuts rendered inside a <c>UniformColumnGrid</c> (issue #160).
/// </summary>
public sealed class HomeWidgetShortcutRowViewModel
{
    /// <summary>Initializes a new instance of the <see cref="HomeWidgetShortcutRowViewModel"/> class.</summary>
    public HomeWidgetShortcutRowViewModel(int columns, IReadOnlyList<HomeWidgetShortcutTileItem> items)
    {
        Columns = Math.Max(1, columns);
        Items = items ?? throw new ArgumentNullException(nameof(items));
    }

    /// <summary>Gets the fixed column count for the row (3 for senior-friendly touch targets).</summary>
    public int Columns { get; }

    /// <summary>Gets the shortcut tiles in this row.</summary>
    public IReadOnlyList<HomeWidgetShortcutTileItem> Items { get; }
}
