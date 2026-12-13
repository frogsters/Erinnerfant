namespace Erinnerfant.Controls;

/// <summary>
/// Keys of the resources the start page publishes for its tiles (issues #29, #42, #76): the item templates and controls
/// read them with <c>DynamicResource</c>, so a change in the settings reaches every tile without view model plumbing.
/// </summary>
public static class DashboardResourceKeys
{
    /// <summary>Whether pictures and gradients are drawn (<see cref="bool"/>).</summary>
    public const string ShowDecorations = "DashboardShowDecorations";

    /// <summary>Whether the grid of contacts shows the names beneath the pictures (<see cref="bool"/>).</summary>
    public const string ShowContactNames = "DashboardShowContactNames";

    /// <summary>How the actions menus are opened (<see cref="Models.InteractionMode"/>).</summary>
    public const string InteractionMode = "DashboardInteractionMode";

    /// <summary>Screen reader hint of a contact (<see cref="string"/>), which depends on the interaction mode.</summary>
    public const string ContactHint = "DashboardContactHintText";

    /// <summary>Screen reader hint of a place (<see cref="string"/>), which depends on the interaction mode.</summary>
    public const string PlaceHint = "DashboardPlaceHintText";
}
