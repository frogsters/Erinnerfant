namespace Erinnerfant.Services.Apps;

/// <summary>
/// Starts another app from a quick-launch tile (issue #38), taking care of the kiosk mode (issue #30). Never throws.
/// </summary>
public interface IExternalAppLauncher
{
    /// <summary>Starts the app <paramref name="packageName"/>.</summary>
    /// <param name="packageName">Android package name of the app.</param>
    ExternalAppLaunchResult Launch(string packageName);
}
