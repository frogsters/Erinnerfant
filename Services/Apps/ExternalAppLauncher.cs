using Erinnerfant.Services.Kiosk;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Apps;

/// <summary>
/// <see cref="IExternalAppLauncher"/> on top of an <see cref="IExternalAppPlatform"/> that respects the kiosk mode.
/// </summary>
/// <remarks>
/// Android behavior (issue #30): in the home launcher mode another app simply starts in its own task, and the home
/// button leads back to Erinnerfant as the default home app. While the screen is pinned ("App anheften"), Android
/// refuses to start activities of other apps (a lock task violation the caller never hears about), so the pinning is
/// ended first and offered again when Erinnerfant resumes, like for phone calls. If the pinning cannot be ended (e.g.
/// it was started from the system overview), the launch is reported as blocked so the start page can explain how to
/// unpin. In the lock task mode of a device policy, only packages the policy allows may start.
/// </remarks>
public sealed class ExternalAppLauncher : IExternalAppLauncher
{
    private readonly IExternalAppPlatform _platform;
    private readonly IKioskService _kiosk;
    private readonly ILogger<ExternalAppLauncher> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExternalAppLauncher"/> class.
    /// </summary>
    public ExternalAppLauncher(IExternalAppPlatform platform, IKioskService kiosk, ILogger<ExternalAppLauncher> logger)
    {
        _platform = platform;
        _kiosk = kiosk;
        _logger = logger;
    }

    /// <inheritdoc />
    public ExternalAppLaunchResult Launch(string packageName)
    {
        if (string.IsNullOrWhiteSpace(packageName))
        {
            return ExternalAppLaunchResult.NotInstalled;
        }

        try
        {
            if (!_platform.IsInstalled(packageName))
            {
                _logger.LogWarning("Quick-launch app {Package} is not installed", packageName);
                return ExternalAppLaunchResult.NotInstalled;
            }

            switch (_kiosk.LockState)
            {
                case KioskLockState.Locked when !_platform.IsPermittedInLockTask(packageName):
                    _logger.LogWarning("Quick-launch app {Package} is not allowed in lock task mode", packageName);
                    return ExternalAppLaunchResult.BlockedByScreenPinning;
                case KioskLockState.Pinned:
                    _kiosk.PrepareForExternalApp();
                    if (_kiosk.IsActive)
                    {
                        _logger.LogWarning("Screen pinning could not be ended before starting {Package}", packageName);
                        return ExternalAppLaunchResult.BlockedByScreenPinning;
                    }

                    break;
            }

            if (!_platform.TryLaunch(packageName))
            {
                _logger.LogWarning("Quick-launch app {Package} has no launcher entry", packageName);
                return ExternalAppLaunchResult.NotInstalled;
            }

            _logger.LogInformation("Started quick-launch app {Package}", packageName);
            return ExternalAppLaunchResult.Launched;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Starting quick-launch app {Package} failed", packageName);
            return ExternalAppLaunchResult.Failed;
        }
    }
}
