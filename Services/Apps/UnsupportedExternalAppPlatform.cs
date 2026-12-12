namespace Erinnerfant.Services.Apps;

/// <summary><see cref="IExternalAppPlatform"/> for platforms that cannot launch other apps.</summary>
public sealed class UnsupportedExternalAppPlatform : IExternalAppPlatform
{
    /// <inheritdoc />
    public bool IsInstalled(string packageName) => false;

    /// <inheritdoc />
    public bool IsPermittedInLockTask(string packageName) => false;

    /// <inheritdoc />
    public bool TryLaunch(string packageName) => false;
}
