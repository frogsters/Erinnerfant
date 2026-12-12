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
}

/// <summary>
/// A grid row of contact avatars: up to <see cref="Columns"/> contacts side by side. The last row may hold fewer
/// contacts; it keeps the column count so that its avatars have the same width as the rows above.
/// </summary>
public sealed class ContactWidgetRow(IReadOnlyList<ContactAvatarViewModel> contacts, int columns = DashboardContactsViewModel.DefaultContactGridColumns)
{
    /// <summary>Gets the contacts of the row from left to right.</summary>
    public IReadOnlyList<ContactAvatarViewModel> Contacts { get; } = contacts;

    /// <summary>Gets the number of equal-width columns of the row, which follows the text size (issue #41).</summary>
    public int Columns { get; } = Math.Max(1, columns);
}

/// <summary>A grid row of place widgets.</summary>
public sealed class PlaceWidgetRow(PlaceTileViewModel left, PlaceTileViewModel? right)
    : DashboardWidgetRow<PlaceTileViewModel>(left, right);

/// <summary>A grid row of open list widgets.</summary>
public sealed class ListWidgetRow(DashboardListWidgetViewModel left, DashboardListWidgetViewModel? right)
    : DashboardWidgetRow<DashboardListWidgetViewModel>(left, right);

/// <summary>
/// A grid row of quick-launch app tiles (issue #38): up to <see cref="Columns"/> tiles side by side. The last row may
/// hold fewer tiles; it keeps the column count so that its tiles have the same width as the rows above.
/// </summary>
public sealed class AppWidgetRow(IReadOnlyList<DashboardAppTileViewModel> apps, int columns)
{
    /// <summary>Gets the app tiles of the row from left to right.</summary>
    public IReadOnlyList<DashboardAppTileViewModel> Apps { get; } = apps;

    /// <summary>Gets the number of equal-width columns of the row, which follows the text size.</summary>
    public int Columns { get; } = Math.Max(1, columns);
}
