namespace Erinnerfant.Services.Places;

/// <summary>What the places map shows (issue #77).</summary>
/// <param name="ShowUnnamedClusters">Whether unnamed clusters are drawn; on by default, switchable on the page.</param>
/// <param name="IsSimpleView">Whether the simple view is on, which hides the automatic suggestions.</param>
public sealed record PlaceOverviewFilter(bool ShowUnnamedClusters = true, bool IsSimpleView = false);

/// <summary>Pure visibility rules of the places overview (issue #77).</summary>
public static class PlaceOverviewVisibility
{
    /// <summary>Gets a value indicating whether <paramref name="item"/> is drawn on the map.</summary>
    public static bool IsOnMap(PlaceOverviewItem item, PlaceOverviewFilter filter)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(filter);
        if (!item.HasPosition)
        {
            return false;
        }

        return item.Kind switch
        {
            PlaceOverviewKind.Place => true,
            PlaceOverviewKind.Suggestion => !filter.IsSimpleView,
            PlaceOverviewKind.UnnamedCluster => filter.ShowUnnamedClusters,
            _ => false
        };
    }

    /// <summary>Gets a value indicating whether <paramref name="item"/> is listed: confirmed places and vehicles.</summary>
    public static bool IsInList(PlaceOverviewItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.Kind is PlaceOverviewKind.Place or PlaceOverviewKind.Vehicle;
    }
}
