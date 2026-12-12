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

/// <summary>A grid row of up to three contact avatars; missing columns in the last row are <c>null</c>.</summary>
public sealed class ContactWidgetRow(ContactAvatarViewModel left, ContactAvatarViewModel? middle, ContactAvatarViewModel? right)
{
    /// <summary>Gets the contact in the left column.</summary>
    public ContactAvatarViewModel Left { get; } = left;

    /// <summary>Gets the contact in the middle column, or <c>null</c> in a last row with a single contact.</summary>
    public ContactAvatarViewModel? Middle { get; } = middle;

    /// <summary>Gets the contact in the right column, or <c>null</c> in a last row with fewer than three contacts.</summary>
    public ContactAvatarViewModel? Right { get; } = right;

    /// <summary>Gets a value indicating whether the middle column holds a contact.</summary>
    public bool HasMiddle => Middle is not null;

    /// <summary>Gets a value indicating whether the right column holds a contact.</summary>
    public bool HasRight => Right is not null;
}

/// <summary>A grid row of place widgets.</summary>
public sealed class PlaceWidgetRow(PlaceTileViewModel left, PlaceTileViewModel? right)
    : DashboardWidgetRow<PlaceTileViewModel>(left, right);

/// <summary>A grid row of open list widgets.</summary>
public sealed class ListWidgetRow(DashboardListWidgetViewModel left, DashboardListWidgetViewModel? right)
    : DashboardWidgetRow<DashboardListWidgetViewModel>(left, right);

/// <summary>A grid row of quick-launch app tiles (issue #38).</summary>
public sealed class AppWidgetRow(DashboardAppTileViewModel left, DashboardAppTileViewModel? right)
    : DashboardWidgetRow<DashboardAppTileViewModel>(left, right);
