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
    private readonly IUserLockService _userLock;
    private readonly ILogger<BackNavigationCoordinator> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="BackNavigationCoordinator"/> class.
    /// </summary>
    public BackNavigationCoordinator(
        INavigationHistory history,
        INavigationService navigation,
        IUserLockService userLock,
        ILogger<BackNavigationCoordinator> logger)
    {
        _history = history;
        _navigation = navigation;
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
        _ = NavigateAsync(target);
        return true;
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
