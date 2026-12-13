namespace Erinnerfant.Services.Navigation;

/// <summary>
/// <see cref="INavigationHistory"/> keeping a stack of top-level routes without duplicates.
/// </summary>
/// <remarks>
/// Returning to a page already in the history drops the pages visited after it, so switching back and forth between two
/// tabs never builds up an endless trail of back steps.
/// </remarks>
public sealed class NavigationHistory : INavigationHistory
{
    private readonly List<string> _routes = [];
    private readonly Lock _gate = new();

    /// <summary>Gets the recorded top-level routes, oldest first.</summary>
    public IReadOnlyList<string> Routes
    {
        get
        {
            lock (_gate)
            {
                return [.. _routes];
            }
        }
    }

    /// <inheritdoc />
    public void Record(string? location)
    {
        var route = NavigationLocation.GetTopLevelRoute(location);
        if (route is null)
        {
            return;
        }

        lock (_gate)
        {
            if (IsStartPage(route))
            {
                _routes.Clear();
                _routes.Add(route);
                return;
            }

            var index = _routes.IndexOf(route);
            if (index >= 0)
            {
                _routes.RemoveRange(index + 1, _routes.Count - index - 1);
                return;
            }

            _routes.Add(route);
        }
    }

    /// <inheritdoc />
    public string? TakeBackTarget(string? currentLocation)
    {
        var current = NavigationLocation.GetTopLevelRoute(currentLocation);
        if (current is null || IsStartPage(current))
        {
            return null;
        }

        lock (_gate)
        {
            var index = _routes.IndexOf(current);
            if (index >= 0)
            {
                _routes.RemoveRange(index, _routes.Count - index);
            }

            return _routes.Count > 0 ? _routes[^1] : Erinnerfant.Services.Routes.Main;
        }
    }

    /// <inheritdoc />
    public void Clear()
    {
        lock (_gate)
        {
            _routes.Clear();
        }
    }

    private static bool IsStartPage(string route) =>
        string.Equals(route, Erinnerfant.Services.Routes.Main, StringComparison.Ordinal);
}
