namespace Erinnerfant.Models;

/// <summary>
/// Presentation of the widget sections on the start page (issues #29, #11, #42): which contacts and places are shown
/// and how the sections are laid out. Only presentation is stored here; contacts and places themselves stay untouched.
/// </summary>
public sealed record DashboardWidgetSettings
{
    private static readonly IReadOnlySet<Guid> NoSelection = new HashSet<Guid>();

    // The layouts are no longer chosen in the settings and not stored (issue #42): the grid is used and the number of
    // widgets side by side follows the text size.
    /// <summary>Gets the layout of the contacts section.</summary>
    public DashboardWidgetLayout ContactsLayout { get; init; } = DashboardWidgetLayout.Grid;

    /// <summary>Gets the layout of the places section.</summary>
    public DashboardWidgetLayout PlacesLayout { get; init; } = DashboardWidgetLayout.Grid;

    /// <summary>Gets the layout of the open lists section.</summary>
    public DashboardWidgetLayout ListsLayout { get; init; } = DashboardWidgetLayout.Grid;

    /// <summary>Gets the favorites shown on the start page (issue #119); before the migration an empty set meant the former automatic choice.</summary>
    public IReadOnlySet<Guid> SelectedContactIds { get; init; } = NoSelection;

    /// <summary>Gets the places chosen for the start page; empty means the automatic choice of home and the most visited.</summary>
    public IReadOnlySet<Guid> SelectedPlaceIds { get; init; } = NoSelection;

    /// <summary>Gets a value indicating whether the appointments widget is shown on the start page (issue #100); off by default.</summary>
    public bool ShowAppointmentsWidget { get; init; }

    /// <summary>Gets a value indicating whether the open lists section is shown on the start page (issue #29); on by default.</summary>
    public bool ShowListsSection { get; init; } = true;

    /// <summary>Gets a value indicating whether the places section is shown on the start page (issue #29); on by default.</summary>
    public bool ShowPlacesSection { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether the one-time favorites migration of issue #119 ran. Since then
    /// <see cref="SelectedContactIds"/> are the favorites and an empty set shows no contact on the start page.
    /// </summary>
    public bool ContactFavoritesMigrated { get; init; }

    /// <summary>
    /// Gets a value indicating whether the last tile of the contacts section opens the phone app (issues #97, #98); off by
    /// default and never shown in the kiosk mode.
    /// </summary>
    public bool ShowPhoneTile { get; init; }

    /// <summary>
    /// Gets a value indicating whether the rotating memory photos widget is shown on the start page (issue #128); on by default,
    /// and hidden automatically when no widget-enabled gallery photos exist.
    /// </summary>
    public bool ShowGalleryWidget { get; init; } = true;
}
