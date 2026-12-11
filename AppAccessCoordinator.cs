using Erinnerfant.Services;
using Erinnerfant.Services.Security;
using Erinnerfant.ViewModels;
using Erinnerfant.Views;
using Microsoft.Extensions.Logging;

namespace Erinnerfant;

/// <summary>
/// Enforces the two-tier security concept in the UI: blocks admin routes while the admin tier is
/// locked, leaves admin pages when it gets locked, locks it when the app goes to the background and
/// shows the optional user-tier lock screen on start and on return from the background.
/// </summary>
public sealed class AppAccessCoordinator
{
    private readonly AppShell _shell;
    private readonly IAdminSessionService _adminSession;
    private readonly IUserLockService _userLock;
    private readonly IServiceProvider _services;
    private readonly ILogger<AppAccessCoordinator> _logger;
    private Window? _window;
    private PinEntryPage? _lockPage;
    private bool _wasStopped;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppAccessCoordinator"/> class.
    /// </summary>
    public AppAccessCoordinator(
        AppShell shell,
        IAdminSessionService adminSession,
        IUserLockService userLock,
        IServiceProvider services,
        ILogger<AppAccessCoordinator> logger)
    {
        _shell = shell;
        _adminSession = adminSession;
        _userLock = userLock;
        _services = services;
        _logger = logger;

        _shell.Navigating += OnShellNavigating;
        _adminSession.StateChanged += OnAdminSessionChanged;
        _userLock.StateChanged += OnUserLockChanged;
    }

    /// <summary>
    /// Creates the app window. It shows an empty page until the user lock state is known, so no
    /// personal data flashes up before the lock screen.
    /// </summary>
    public Window CreateWindow()
    {
        if (_window is not null)
        {
            _window.Stopped -= OnWindowStopped;
            _window.Resumed -= OnWindowResumed;
        }

        _window = new Window(new ContentPage());
        _window.Stopped += OnWindowStopped;
        _window.Resumed += OnWindowResumed;
        _ = ShowInitialPageAsync();
        return _window;
    }

    private async Task ShowInitialPageAsync()
    {
        try
        {
            await _userLock.LockIfEnabledAsync();
        }
        catch (Exception ex)
        {
            // The user tier only contains the daily functions; a broken keystore must not lock the senior out.
            _logger.LogError(ex, "Checking the user lock failed; opening the app unlocked");
        }

        await MainThread.InvokeOnMainThreadAsync(SyncLockScreenAsync);
    }

    private void OnShellNavigating(object? sender, ShellNavigatingEventArgs e)
    {
        var target = e.Target?.Location?.OriginalString;
        if (!_adminSession.IsAdminUnlocked && AdminRoutes.RequiresAdmin(target))
        {
            _logger.LogWarning("Navigation to {Target} blocked: admin tier is locked", target);
            e.Cancel();
        }
    }

    private void OnWindowStopped(object? sender, EventArgs e)
    {
        _wasStopped = true;
        _adminSession.Lock(AdminLockReason.AppBackgrounded);
    }

    private async void OnWindowResumed(object? sender, EventArgs e)
    {
        if (!_wasStopped)
        {
            return;
        }

        _wasStopped = false;
        try
        {
            await _userLock.LockIfEnabledAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Locking the user tier on resume failed");
        }
    }

    private void OnAdminSessionChanged(object? sender, EventArgs e)
    {
        if (_adminSession.IsAdminUnlocked)
        {
            return;
        }

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                if (AdminRoutes.RequiresAdmin(_shell.CurrentState?.Location?.OriginalString))
                {
                    await _shell.GoToAsync($"//{Routes.Main}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Leaving the admin area after locking failed");
            }
        });
    }

    private void OnUserLockChanged(object? sender, EventArgs e) =>
        MainThread.BeginInvokeOnMainThread(async () => await SyncLockScreenAsync());

    /// <summary>Shows or hides the lock screen to match <see cref="IUserLockService.IsLocked"/>; idempotent.</summary>
    private async Task SyncLockScreenAsync()
    {
        if (_window is null)
        {
            return;
        }

        try
        {
            if (_userLock.IsLocked && _lockPage is null)
            {
                var lockPage = _services.GetRequiredService<PinEntryPage>();
                lockPage.ViewModel.Configure(PinEntryMode.UnlockUser);
                _lockPage = lockPage;

                if (_window.Page == _shell)
                {
                    await _shell.Navigation.PushModalAsync(lockPage, animated: false);
                }
                else
                {
                    _window.Page = lockPage;
                }
            }
            else if (!_userLock.IsLocked && _lockPage is not null)
            {
                var lockPage = _lockPage;
                _lockPage = null;

                if (_window.Page == lockPage)
                {
                    _window.Page = _shell;
                }
                else
                {
                    await _shell.Navigation.PopModalAsync(animated: false);
                }
            }
            else if (!_userLock.IsLocked && _window.Page != _shell)
            {
                _window.Page = _shell;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Updating the lock screen failed");
        }
    }
}
