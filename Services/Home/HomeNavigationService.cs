using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Home;

/// <summary>
/// <see cref="IHomeNavigationService"/> on top of <see cref="INavigationStackHost"/> and <see cref="INavigationService"/>.
/// </summary>
/// <remarks>
/// The lock screen of the user tier is a modal page, so a locked app is left alone entirely. A second request while one is
/// running is dropped: the first one already ends on the start page, and the navigation itself raises the shell events the
/// tab hook listens to.
/// </remarks>
public sealed class HomeNavigationService : IHomeNavigationService
{
    private readonly INavigationStackHost _stacks;
    private readonly INavigationService _navigation;
    private readonly IUserLockService _userLock;
    private readonly ILogger<HomeNavigationService> _logger;
    private int _running;
    private int _pending;

    /// <summary>
    /// Initializes a new instance of the <see cref="HomeNavigationService"/> class.
    /// </summary>
    public HomeNavigationService(
        INavigationStackHost stacks,
        INavigationService navigation,
        IUserLockService userLock,
        ILogger<HomeNavigationService> logger)
    {
        _stacks = stacks;
        _navigation = navigation;
        _userLock = userLock;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task ApplyPendingHomeAsync()
    {
        if (Interlocked.Exchange(ref _pending, 0) == 0)
        {
            return Task.CompletedTask;
        }

        return GoHomeAsync();
    }

    /// <inheritdoc />
    public async Task GoHomeAsync()
    {
        if (_userLock.IsLocked)
        {
            _logger.LogInformation("Home request ignored: the lock screen is shown");
            return;
        }

        // Before the shell is shown (e.g. a cold start by the home button) nothing can be reset yet. The request is kept
        // and run by ApplyPendingHomeAsync once the shell is shown, because the restored shell may show another page.
        if (_stacks.CurrentLocation is null)
        {
            Volatile.Write(ref _pending, 1);
            _logger.LogInformation("Home request kept until the shell is shown");
            return;
        }

        if (Interlocked.Exchange(ref _running, 1) == 1)
        {
            return;
        }

        try
        {
            await _stacks.DismissModalPagesAsync(() => _userLock.IsLocked);
            await _stacks.PopAllToRootAsync();
            if (!HomeRoute.IsStartPage(_stacks.CurrentLocation))
            {
                await _navigation.GoToAsync(Routes.Main);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Returning to the start page failed");
        }
        finally
        {
            Volatile.Write(ref _running, 0);
        }
    }
}
