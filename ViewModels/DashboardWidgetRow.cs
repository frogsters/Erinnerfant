namespace Erinnerfant.ViewModels;

/// <summary>
/// One row of a widget section in the grid layout of the start page: two widgets side by side, the last row may hold
/// only one. Plain rows are used because a wrapping FlexLayout in a scrolling page can swallow taps on Android.
/// </summary>
/// <typeparam name="T">The widget view model.</typeparam>
public class DashboardWidgetRow<T>(T left, T? right)
    where T : class
{
    /// <summary>Gets the widget in the left column.</summary>
    public T Left { get; } = left;

    /// <summary>Gets the widget in the right column, or <c>null</c> in a last row with a single widget.</summary>
    public T? Right { get; } = right;

    /// <summary>Gets a value indicating whether the right column holds a widget.</summary>
    public bool HasRight => Right is not null;

    /// <summary>Gets a value indicating whether the row holds exactly these widget instances (issue #54).</summary>
    public bool Holds(T left, T? right) => ReferenceEquals(Left, left) && ReferenceEquals(Right, right);
}

/// <summary>
/// A grid row of equal-width tiles: up to <see cref="Columns"/> tiles side by side. The last row may hold fewer tiles;
/// it keeps the column count so that its tiles have the same width as the rows above.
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

/// <summary>A grid row of contact avatars; the last row may hold fewer contacts but keeps the column count.</summary>
public sealed class ContactWidgetRow(IReadOnlyList<ContactAvatarViewModel> contacts, int columns = DashboardContactsViewModel.DefaultContactGridColumns)
    : DashboardColumnRow<ContactAvatarViewModel>(contacts, columns)
{
    /// <summary>Gets the contacts of the row from left to right.</summary>
    public IReadOnlyList<ContactAvatarViewModel> Contacts => Items;
}

/// <summary>A grid row of place widgets.</summary>
public sealed class PlaceWidgetRow(PlaceTileViewModel left, PlaceTileViewModel? right)
    : DashboardWidgetRow<PlaceTileViewModel>(left, right);

/// <summary>A grid row of open list widgets.</summary>
public sealed class ListWidgetRow(DashboardListWidgetViewModel left, DashboardListWidgetViewModel? right)
    : DashboardWidgetRow<DashboardListWidgetViewModel>(left, right);

/// <summary>A grid row of quick-launch app tiles (issue #38); the last row may hold fewer tiles but keeps the column count.</summary>
public sealed class AppWidgetRow(IReadOnlyList<DashboardAppTileViewModel> apps, int columns)
    : DashboardColumnRow<DashboardAppTileViewModel>(apps, columns)
{
    /// <summary>Gets the app tiles of the row from left to right.</summary>
    public IReadOnlyList<DashboardAppTileViewModel> Apps => Items;
}
