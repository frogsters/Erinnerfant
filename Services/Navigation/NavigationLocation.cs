namespace Erinnerfant.Services.Navigation;

/// <summary>
/// Reads shell locations such as <c>//GamesPage/FindHugoPage</c> or <c>//DiaryPage?filter=calls</c>.
/// </summary>
public static class NavigationLocation
{
    /// <summary>
    /// Gets the route of the top-level page a location belongs to, e.g. <c>GamesPage</c> for <c>//GamesPage/FindHugoPage</c>,
    /// or <c>null</c> for an empty location.
    /// </summary>
    /// <param name="location">A shell location, absolute or not, optionally with a query.</param>
    public static string? GetTopLevelRoute(string? location)
    {
        if (string.IsNullOrWhiteSpace(location))
        {
            return null;
        }

        var path = location.Split('?', 2)[0].Trim().Trim('/');
        var route = path.Split('/', 2)[0];
        return route.Length == 0 ? null : route;
    }
}
