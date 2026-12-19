using Erinnerfant.Services;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Home;
using Erinnerfant.Services.HomeWidgets;
using Erinnerfant.Services.Phone;
using Erinnerfant.Services.Places;
using Erinnerfant.Services.Proactive;
using Erinnerfant.Services.Security;
using Erinnerfant.ViewModels;
using Erinnerfant.Views;
using Microsoft.Extensions.Logging;

namespace Erinnerfant;

/// <summary>
/// Enforces the two-tier security concept and the feature flags in the UI: blocks admin routes while
/// the admin tier is locked and pages of disabled features, leaves such pages when they become
/// unavailable, locks the admin tier on return from the background if it was idle too long and shows the optional
/// user-tier lock screen on start and on return from the background. It also opens the call note page
/// requested by the "Worum ging es?" notification, the target of a tapped card notification and the phone page for a dialing
/// request of another app (issue #97) once the shell is shown and unlocked, and keeps the location tracking in line with the feature, the switch and the permissions. It
/// schedules the periodic worker for proactive hints and runs it on start and on return from the background.
/// </summary>
public sealed class AppAccessCoordinator
{
    private readonly IAdminSessionService _adminSession;
    private readonly IUserLockService _userLock;
    private readonly IFeatureFlagService _features;
    private readonly ICallLogService _callLog;
    private readonly IPendingCallNoteCoordinator _pendingCallNotes;
    private readonly IPendingCardLaunchCoordinator _pendingCardLaunches;
    private readonly IPendingDialCoordinator _pendingDials;
    private readonly IPendingSharedLinkStore _pendingSharedLinks;
    private readonly IPlaceTrackingService _placeTracking;
    private readonly IProactiveWorkerScheduler _proactiveScheduler;
    private readonly IServiceProvider _services;
    private readonly ILogger<AppAccessCoordinator> _logger;
    private AppShell? _shell;
    private Window? _window;
    private PinEntryPage? _lockPage;
    private bool _wasStopped;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppAccessCoordinator"/> class.
    /// </summary>
    /// <remarks>
    /// The <see cref="AppShell"/> is deliberately not injected here: this class is a dependency of
    /// <see cref="App"/>, and creating the shell before <c>App.InitializeComponent()</c> has loaded the
    /// app resources makes its <c>StaticResource</c> lookups fail (see issue #16).
    /// </remarks>
    public AppAccessCoordinator(
        IAdminSessionService adminSession,
        IUserLockService userLock,
        IFeatureFlagService features,
        ICallLogService callLog,
        IPendingCallNoteCoordinator pendingCallNotes,
        IPendingCardLaunchCoordinator pendingCardLaunches,
        IPendingDialCoordinator pendingDials,
        IPendingSharedLinkStore pendingSharedLinks,
        IPlaceTrackingService placeTracking,
        IProactiveWorkerScheduler proactiveScheduler,
        IServiceProvider services,
        ILogger<AppAccessCoordinator> logger)
    {
        _adminSession = adminSession;
        _userLock = userLock;
        _features = features;
        _callLog = callLog;
        _pendingCallNotes = pendingCallNotes;
        _pendingCardLaunches = pendingCardLaunches;
        _pendingDials = pendingDials;
        _pendingSharedLinks = pendingSharedLinks;
        _placeTracking = placeTracking;
        _proactiveScheduler = proactiveScheduler;
        _services = services;
        _logger = logger;

        _adminSession.StateChanged += OnAdminSessionChanged;
        _userLock.StateChanged += OnUserLockChanged;
        _features.FlagsChanged += OnFlagsChanged;
        _pendingCallNotes.CallNoteRequested += OnCallNoteRequested;
        _pendingCardLaunches.CardLaunchRequested += OnCardLaunchRequested;
        _pendingDials.DialRequested += OnDialRequested;
        _pendingSharedLinks.ExternalSharePendingChanged += OnSharedLinkPending;
    }

    /// <summary>
    /// Creates the app window. It shows an empty page until the feature flags are loaded and the user
    /// lock state is known, so neither personal data nor disabled features flash up.
    /// </summary>
    public Window CreateWindow()
    {
        if (_window is not null)
        {
            _window.Stopped -= OnWindowStopped;
            _window.Resumed -= OnWindowResumed;
            _window.Activated -= OnWindowActivated;
        }

        if (_shell is null)
        {
            _shell = _services.GetRequiredService<AppShell>();
            _shell.Navigating += OnShellNavigating;
        }

        _window = new Window(new ContentPage());
        _window.Stopped += OnWindowStopped;
        _window.Resumed += OnWindowResumed;
        _window.Activated += OnWindowActivated;
        _ = ShowInitialPageAsync();
        return _window;
    }

    private async Task ShowInitialPageAsync()
    {
        try
        {
            await _features.InitializeAsync();
        }
        catch (Exception ex)
        {
            // Never leave the window on the empty placeholder page.
            _logger.LogError(ex, "Initializing the feature flags failed; using the defaults");
        }

        try
        {
            await _userLock.LockIfEnabledAsync();
        }
        catch (Exception ex)
        {
            // The user tier only contains the daily functions; a broken keystore must not lock the senior out.
            _logger.LogError(ex, "Checking the user lock failed; opening the app unlocked");
        }

        // Never throws; announces a detected call that could not be announced before.
        await _callLog.CheckPendingCallAsync();

        // Never throws; runs alongside the UI because recording finished stays may take a while.
        _ = _placeTracking.SyncTrackingAsync();

        _proactiveScheduler.Schedule();
        _ = RunProactiveWorkerAsync();

        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            await SyncLockScreenAsync();
            await OpenPendingAsync();
        });
    }

    /// <summary>
    /// Runs the proactive worker once. It is resolved only now, never at construction, so the card system it depends on
    /// is not created while the <see cref="App"/> constructor runs (see issue #16).
    /// </summary>
    private async Task RunProactiveWorkerAsync()
    {
        try
        {
            await _services.GetRequiredService<IProactiveWorkerService>().RunAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Running the proactive worker failed");
        }
    }

    private void OnShellNavigating(object? sender, ShellNavigatingEventArgs e)
    {
        var target = e.Target?.Location?.OriginalString;
        if (!_adminSession.IsAdminUnlocked && AdminRoutes.RequiresAdmin(target))
        {
            _logger.LogWarning("Navigation to {Target} blocked: admin tier is locked", target);
            e.Cancel();
        }
        else if (!FeatureRoutes.IsAvailable(target, _features))
        {
            _logger.LogWarning("Navigation to {Target} blocked: feature is disabled", target);
            e.Cancel();
        }
    }

    private void OnWindowStopped(object? sender, EventArgs e)
    {
        _wasStopped = true;

        // Going to the background or closing the app does not lock the caregiver area; it only ends after
        // AdminSessionService.InactivityTimeout without input or when the caregiver ends it (issue #157).
    }

    /// <summary>The app is in the foreground again (also after a pause without a stop), so a pending system screen is over.</summary>
    private void OnWindowActivated(object? sender, EventArgs e)
    {
        _services.GetService<IExternalSystemUiGuard>()?.End();

        // Timers may not run while the app is in the background, so the idle time is checked again on return (issue #157).
        _adminSession.CheckInactivity();
    }

    private async void OnWindowResumed(object? sender, EventArgs e)
    {
        if (!_wasStopped)
        {
            return;
        }

        _wasStopped = false;

        // Picks up permissions granted or withdrawn in the system settings meanwhile.
        _ = _callLog.CheckPendingCallAsync();
        _ = _placeTracking.SyncTrackingAsync();
        _ = RunProactiveWorkerAsync();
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
        if (!_adminSession.IsAdminUnlocked)
        {
            LeaveIf(AdminRoutes.RequiresAdmin, "Leaving the admin area after locking failed");
        }
    }

    private void OnFlagsChanged(object? sender, EventArgs e) =>
        LeaveIf(location => !FeatureRoutes.IsAvailable(location, _features), "Leaving the page of a disabled feature failed");

    /// <summary>Returns to the start page if <paramref name="mustLeave"/> applies to the current location.</summary>
    private void LeaveIf(Func<string?, bool> mustLeave, string errorMessage)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                if (_shell is not null && mustLeave(_shell.CurrentState?.Location?.OriginalString))
                {
                    // The home navigation empties every stack, so the start page itself appears and not a page left under
                    // it, e.g. the PIN page of the caregiver area (issue #147).
                    if (_services.GetService<IHomeNavigationService>() is { } home)
                    {
                        await home.GoHomeAsync();
                    }
                    else
                    {
                        await _shell.GoToAsync($"//{Routes.Main}");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{Message}", errorMessage);
            }
        });
    }

    private void OnUserLockChanged(object? sender, EventArgs e) =>
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await SyncLockScreenAsync();
            await OpenPendingAsync();
        });

    private void OnCallNoteRequested(object? sender, EventArgs e) =>
        MainThread.BeginInvokeOnMainThread(async () => await OpenPendingAsync());

    private void OnCardLaunchRequested(object? sender, EventArgs e) =>
        MainThread.BeginInvokeOnMainThread(async () => await OpenPendingAsync());

    private void OnDialRequested(object? sender, EventArgs e) =>
        MainThread.BeginInvokeOnMainThread(async () => await OpenPendingAsync());

    private void OnSharedLinkPending(object? sender, EventArgs e) =>
        MainThread.BeginInvokeOnMainThread(async () => await OpenPendingAsync());

    /// <summary>Opens what a tapped notification asked for; see <see cref="CanOpenPending"/>.</summary>
    private async Task OpenPendingAsync()
    {
        await OpenPendingCallNoteAsync();
        await OpenPendingCardLaunchAsync();
        await OpenPendingDialAsync();
        await OpenPendingSharedLinkAsync();
    }

    /// <summary>
    /// Gets a value indicating whether a waiting request can be opened now. It stays pending while the shell is not
    /// shown or loaded yet, or while the user tier is locked, and is opened once that changes.
    /// </summary>
    private bool CanOpenPending(bool hasPending)
    {
        if (_window is null || _shell is null || _window.Page != _shell || _userLock.IsLocked || !hasPending)
        {
            return false;
        }

        if (!_shell.IsLoaded)
        {
            _shell.Loaded -= OnShellLoaded;
            _shell.Loaded += OnShellLoaded;
            return false;
        }

        return true;
    }

    /// <summary>
    /// Opens the target of the tapped card notification: the list of a list hint, otherwise the card's own target or the
    /// tasks. The launch service is resolved only now, so the card system is not created while the <see cref="App"/>
    /// constructor runs (see issue #16).
    /// </summary>
    private async Task OpenPendingCardLaunchAsync()
    {
        if (!CanOpenPending(_pendingCardLaunches.HasPending) || !_pendingCardLaunches.TryTake(out var cardId))
        {
            return;
        }

        try
        {
            await _services.GetRequiredService<ICardLaunchService>().OpenAsync(cardId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Opening the target of card {CardId} failed", cardId);
        }
    }

    /// <summary>
    /// Opens the call note page requested by the notification, with voice input ready.
    /// </summary>
    private async Task OpenPendingCallNoteAsync()
    {
        var shell = _shell;
        if (shell is null || !CanOpenPending(_pendingCallNotes.HasPending) || !_pendingCallNotes.TryTake(out var callRecordId))
        {
            return;
        }

        if (!_features.IsEnabled(FeatureNames.CallLog))
        {
            _logger.LogInformation("Call note {CallRecordId} not opened: the feature is disabled", callRecordId);
            return;
        }

        try
        {
            await shell.GoToAsync(
                $"//{Routes.Diary}/{Routes.CallNote}",
                CallNoteViewModel.CreateParameters(callRecordId, startVoiceInput: true));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Opening the note on call {CallRecordId} failed", callRecordId);
        }
    }

    /// <summary>
    /// Shows the phone page for a dialing request; the page takes the number from the coordinator when it appears, so the request
    /// is not taken here.
    /// </summary>
    private async Task OpenPendingDialAsync()
    {
        var shell = _shell;
        if (shell is null || !CanOpenPending(_pendingDials.HasPending))
        {
            return;
        }

        try
        {
            // On the phone page itself the page takes the request; a sub-page such as the contact editor is left.
            if (shell.CurrentState?.Location?.OriginalString.Trim('/') != Routes.PhoneTab)
            {
                await shell.GoToAsync($"//{Routes.PhoneTab}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Opening the phone page for a dialing request failed");
        }
    }

    /// <summary>Opens the save-shortcut flow (or caregiver PIN prompt) for an externally shared browser link (issue #161).</summary>
    private async Task OpenPendingSharedLinkAsync()
    {
        if (!CanOpenPending(_pendingSharedLinks.HasPendingExternalShare))
        {
            return;
        }

        try
        {
            await _services.GetRequiredService<ISharedLinkCoordinator>().ProcessPendingExternalShareAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Opening an externally shared browser link failed");
        }
    }

    private async void OnShellLoaded(object? sender, EventArgs e)
    {
        if (_shell is not null)
        {
            _shell.Loaded -= OnShellLoaded;
        }

        await OpenPendingAsync();
    }

    /// <summary>Shows or hides the lock screen to match <see cref="IUserLockService.IsLocked"/>; idempotent.</summary>
    private async Task SyncLockScreenAsync()
    {
        if (_window is null || _shell is null)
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
