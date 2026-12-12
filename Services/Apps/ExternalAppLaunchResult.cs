namespace Erinnerfant.Services.Apps;

/// <summary>Outcome of starting another app from a quick-launch tile (issue #38).</summary>
public enum ExternalAppLaunchResult
{
    /// <summary>The app was started.</summary>
    Launched,

    /// <summary>The app is no longer installed or has no launcher entry.</summary>
    NotInstalled,

    /// <summary>Screen pinning or lock task mode is still active, so Android would refuse to start the app.</summary>
    BlockedByScreenPinning,

    /// <summary>Starting the app failed unexpectedly.</summary>
    Failed
}
