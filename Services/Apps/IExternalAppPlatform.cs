namespace Erinnerfant.Services.Apps;

/// <summary>
/// Platform access for starting other apps (issue #38). Members may throw; <see cref="IExternalAppLauncher"/> guards
/// and logs every call.
/// </summary>
public interface IExternalAppPlatform
{
    /// <summary>Gets a value indicating whether <paramref name="packageName"/> is installed with a launcher entry.</summary>
    bool IsInstalled(string packageName);

    /// <summary>
    /// Gets a value indicating whether a device policy allows <paramref name="packageName"/> in lock task mode, so it
    /// may start while the app is locked to the screen.
    /// </summary>
    bool IsPermittedInLockTask(string packageName);

    /// <summary>Starts the launcher activity of <paramref name="packageName"/> in its own task.</summary>
    /// <returns><c>false</c> if the package has no launcher entry.</returns>
    bool TryLaunch(string packageName);
}
