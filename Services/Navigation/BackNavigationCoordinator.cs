using Erinnerfant.Services.Home;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Navigation;

/// <summary>
/// <see cref="IBackNavigationCoordinator"/> on top of <see cref="INavigationHistory"/> and <see cref="INavigationService"/>.
/// </summary>
public sealed class BackNavigationCoordinator : IBackNavigationCoordinator
{
    private readonly INavigationHistory _history;
    private readonly INavigationService _navigation;
    private readonly IHomeNavigationService _home;
    private readonly IUserLockService _userLock;
    private readonly ILogger<BackNavigationCoordinator> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="BackNavigationCoordinator"/> class.
    /// </summary>
    public BackNavigationCoordinator(
        INavigationHistory history,
        INavigationService navigation,
        IHomeNavigationService home,
        IUserLockService userLock,
        ILogger<BackNavigationCoordinator> logger)
    {
        _history = history;
        _navigation = navigation;
        _home = home;
        _userLock = userLock;
        _logger = logger;
    }

    /// <inheritdoc />
    public void OnNavigated(string? location) => _history.Record(location);

    /// <inheritdoc />
    public bool TryHandleBack(string? currentLocation)
    {
        if (_userLock.IsLocked)
        {
            return false;
        }

        var target = _history.TakeBackTarget(currentLocation);
        if (target is null)
        {
            return false;
        }

        _logger.LogInformation("Back from {Location} returns to {Route}", currentLocation, target);

        // The start page is always shown clean: every stack is emptied, so no page left under it (e.g. the PIN page of
        // the caregiver area) appears instead of the start page (issue #147).
        _ = string.Equals(target, Routes.Main, StringComparison.Ordinal) ? GoHomeAsync() : NavigateAsync(target);
        return true;
    }

    private async Task GoHomeAsync()
    {
        // Never throws.
        await _home.GoHomeAsync();
    }

    private async Task NavigateAsync(string route)
    {
        try
        {
            await _navigation.GoToAsync(route);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Returning to {Route} failed", route);
        }
    }
}
