namespace Erinnerfant.ViewModels;

/// <summary>
/// A grid row of equal-width tiles side by side. Plain rows are used because a wrapping FlexLayout in a scrolling page
/// can swallow taps on Android. Contact and app rows keep the column count of the grid in a short last row, so their
/// tiles have the same width as the rows above; widget rows (<see cref="PlaceWidgetRow"/>, <see cref="ListWidgetRow"/>)
/// set <see cref="Columns"/> to the number of their tiles, so a short row fills the full width.
/// </summary>
/// <typeparam name="T">The tile view model.</typeparam>
public abstract class DashboardColumnRow<T>(IReadOnlyList<T> items, int columns)
    where T : class
{
    /// <summary>Gets the tiles of the row from left to right.</summary>
    public IReadOnlyList<T> Items { get; } = items;

    /// <summary>Gets the number of equal-width columns of the row, which follows the text size (issue #41).</summary>
    public int Columns { get; } = Math.Max(1, columns);

    /// <summary>Gets a value indicating whether the row holds exactly these tile instances in these columns (issue #54).</summary>
    public bool Holds(IReadOnlyList<T> items, int columns) =>
        Columns == Math.Max(1, columns) && Items.Count == items.Count && Items.Zip(items).All(p => ReferenceEquals(p.First, p.Second));
}

/// <summary>
/// A grid row of contact avatars; the last row may hold fewer contacts but keeps the column count. A row that holds only the
/// phone tile starts in its last column (issue #98).
/// </summary>
public sealed class ContactWidgetRow(IReadOnlyList<ContactAvatarViewModel> contacts, int columns = DashboardContactsViewModel.DefaultContactGridColumns, int firstColumn = 0)
    : DashboardColumnRow<ContactAvatarViewModel>(contacts, columns)
{
    /// <summary>Gets the contacts of the row from left to right.</summary>
    public IReadOnlyList<ContactAvatarViewModel> Contacts => Items;

    /// <summary>Gets the column of the first tile, counted from 0.</summary>
    public int FirstColumn { get; } = Math.Max(0, firstColumn);

    /// <summary>Gets a value indicating whether the row holds exactly these tile instances in these columns (issue #54).</summary>
    public bool Holds(IReadOnlyList<ContactAvatarViewModel> items, int columns, int firstColumn) =>
        FirstColumn == Math.Max(0, firstColumn) && Holds(items, columns);
}

/// <summary>A grid row of place widgets that share the full width equally (issue #66).</summary>
public sealed class PlaceWidgetRow(IReadOnlyList<PlaceTileViewModel> places, int columns)
    : DashboardColumnRow<PlaceTileViewModel>(places, columns)
{
    /// <summary>Gets the place widgets of the row from left to right.</summary>
    public IReadOnlyList<PlaceTileViewModel> Places => Items;
}

/// <summary>A grid row of open list widgets that share the full width equally (issue #66).</summary>
public sealed class ListWidgetRow(IReadOnlyList<DashboardListWidgetViewModel> lists, int columns)
    : DashboardColumnRow<DashboardListWidgetViewModel>(lists, columns)
{
    /// <summary>Gets the list widgets of the row from left to right.</summary>
    public IReadOnlyList<DashboardListWidgetViewModel> Lists => Items;
}

/// <summary>A grid row of quick-launch app tiles (issue #38); the last row may hold fewer tiles but keeps the column count.</summary>
public sealed class AppWidgetRow(IReadOnlyList<DashboardAppTileViewModel> apps, int columns)
    : DashboardColumnRow<DashboardAppTileViewModel>(apps, columns)
{
    /// <summary>Gets the app tiles of the row from left to right.</summary>
    public IReadOnlyList<DashboardAppTileViewModel> Apps => Items;
}
