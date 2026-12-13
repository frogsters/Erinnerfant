using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Dashboard;

/// <summary>
/// The screen reader hints of the start page tiles for each interaction mode (issue #76), so a hint never promises a long
/// press in the mode where a long press counts as a tap.
/// </summary>
public static class InteractionHints
{
    /// <summary>Gets the hint of a contact: a tap calls.</summary>
    public static string Contact(InteractionMode mode) => mode switch
    {
        InteractionMode.Both => AppResources.DashboardContactHintBoth,
        InteractionMode.ButtonOnly => AppResources.DashboardContactHintButton,
        _ => AppResources.DashboardContactHint
    };

    /// <summary>Gets the hint of a place: a tap shows it on the map.</summary>
    public static string Place(InteractionMode mode) => mode switch
    {
        InteractionMode.Both => AppResources.DashboardPlaceHintBoth,
        InteractionMode.ButtonOnly => AppResources.DashboardPlaceHintButton,
        _ => AppResources.DashboardPlaceHint
    };
}
