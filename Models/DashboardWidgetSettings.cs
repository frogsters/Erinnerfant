namespace Erinnerfant.Models;

/// <summary>
/// Presentation of the widget sections on the start page (issues #29, #11): the layout of each section and which
/// contacts and places are shown. Only presentation is stored here; contacts and places themselves stay untouched.
/// </summary>
public sealed record DashboardWidgetSettings
{
    private static readonly IReadOnlySet<Guid> NoSelection = new HashSet<Guid>();

    // Grid is the default of all three sections: compact widgets side by side keep the start page short, and the
    // list layout stays one tap away in the settings.
    /// <summary>Gets the layout of the contacts section.</summary>
    public DashboardWidgetLayout ContactsLayout { get; init; } = DashboardWidgetLayout.Grid;

    /// <summary>Gets the layout of the places section.</summary>
    public DashboardWidgetLayout PlacesLayout { get; init; } = DashboardWidgetLayout.Grid;

    /// <summary>Gets the layout of the open lists section.</summary>
    public DashboardWidgetLayout ListsLayout { get; init; } = DashboardWidgetLayout.Grid;

    /// <summary>Gets the contacts chosen for the start page; empty means the automatic choice of the most important ones.</summary>
    public IReadOnlySet<Guid> SelectedContactIds { get; init; } = NoSelection;

    /// <summary>Gets the places chosen for the start page; empty means the automatic choice of home and the most visited.</summary>
    public IReadOnlySet<Guid> SelectedPlaceIds { get; init; } = NoSelection;
}
