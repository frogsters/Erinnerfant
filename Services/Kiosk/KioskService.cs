using Erinnerfant.Models;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Kiosk;

/// <summary>
/// <see cref="IKioskService"/> holding the session rules of the kiosk mode on top of an <see cref="IKioskPlatform"/>.
/// </summary>
public sealed class KioskService : IKioskService
{
    private readonly ISettingsService _settings;
    private readonly IKioskPlatform _platform;
    private readonly ILogger<KioskService> _logger;
    private bool _startPending;
    private bool _launcherAligned;

    /// <summary>
    /// Initializes a new instance of the <see cref="KioskService"/> class.
    /// </summary>
    public KioskService(ISettingsService settings, IKioskPlatform platform, ILogger<KioskService> logger)
    {
        _settings = settings;
        _platform = platform;
        _logger = logger;
        _startPending = platform.IsSupported && settings.Current.StartInKioskMode;
        _settings.Changed += OnSettingsChanged;
    }

    /// <inheritdoc />
    public bool IsSupported => _platform.IsSupported;

    /// <inheritdoc />
    public KioskLockState LockState => Guard(() => _platform.LockState, KioskLockState.Inactive, "Reading the lock task state");

    /// <inheritdoc />
    public bool IsActive => LockState != KioskLockState.Inactive;

    /// <inheritdoc />
    public bool IsDefaultHomeApp => Guard(() => _platform.IsDefaultHomeApp, false, "Reading the default home app");

    /// <inheritdoc />
    public void OnAppResumed()
    {
        if (!_platform.IsSupported)
        {
            return;
        }

        if (!_launcherAligned)
        {
            _launcherAligned = true;
            AlignHomeLauncher(_settings.Current.EnableHomeLauncher);
        }

        if (!_startPending)
        {
            return;
        }

        // One attempt per pending start: a declined confirmation must not come back on every resume.
        _startPending = false;
        if (!IsActive)
        {
            _logger.LogInformation("Starting the kiosk mode on resume");
            StartLockTask();
        }
    }

    /// <inheritdoc />
    public void RequestStartOnNextResume() => _startPending = _platform.IsSupported;

    /// <inheritdoc />
    public bool TryStart()
    {
        _startPending = false;
        if (!_platform.IsSupported)
        {
            return false;
        }

        if (IsActive)
        {
            return true;
        }

        _logger.LogInformation("Starting the kiosk mode on request");
        return StartLockTask();
    }

    /// <inheritdoc />
    public bool TryStop()
    {
        _startPending = false;
        if (!_platform.IsSupported || !IsActive)
        {
            return true;
        }

        _logger.LogInformation("Ending the kiosk mode on request");
        return StopLockTask();
    }

    /// <inheritdoc />
    public void PrepareForExternalApp()
    {
        if (!_platform.IsSupported || !IsActive)
        {
            return;
        }

        _logger.LogInformation("Pausing the kiosk mode for another app");
        _startPending = StopLockTask();
    }

    /// <inheritdoc />
    public bool TryOpenHomeSettings()
    {
        if (!_platform.IsSupported)
        {
            return false;
        }

        PrepareForExternalApp();
        return Guard(
            () =>
            {
                _platform.OpenHomeSettings();
                return true;
            },
            false,
            "Opening the home app settings");
    }

    private void OnSettingsChanged(object? sender, AppSettings settings)
    {
        if (!_platform.IsSupported)
        {
            return;
        }

        if (!settings.StartInKioskMode)
        {
            _startPending = false;
        }

        AlignHomeLauncher(settings.EnableHomeLauncher);
    }

    private void AlignHomeLauncher(bool enabled)
    {
        Guard(
            () =>
            {
                if (_platform.IsHomeLauncherEnabled != enabled)
                {
                    _platform.SetHomeLauncherEnabled(enabled);
                    _logger.LogInformation("Home launcher entry {State}", enabled ? "enabled" : "disabled");
                }

                return true;
            },
            false,
            "Switching the home launcher entry");
    }

    private bool StartLockTask() => Guard(
        () =>
        {
            _platform.StartLockTask();
            return true;
        },
        false,
        "Starting the kiosk mode");

    private bool StopLockTask() => Guard(
        () =>
        {
            _platform.StopLockTask();
            return true;
        },
        false,
        "Ending the kiosk mode");

    private T Guard<T>(Func<T> action, T fallback, string operation)
    {
        try
        {
            return action();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Operation} failed", operation);
            return fallback;
        }
    }
}
