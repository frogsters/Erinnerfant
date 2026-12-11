namespace Erinnerfant.Services.Kiosk;

/// <summary><see cref="IKioskPlatform"/> for platforms without screen pinning and home launchers; does nothing.</summary>
public sealed class UnsupportedKioskPlatform : IKioskPlatform
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public KioskLockState LockState => KioskLockState.Inactive;

    /// <inheritdoc />
    public bool IsHomeLauncherEnabled => false;

    /// <inheritdoc />
    public bool IsDefaultHomeApp => false;

    /// <inheritdoc />
    public void StartLockTask()
    {
    }

    /// <inheritdoc />
    public void StopLockTask()
    {
    }

    /// <inheritdoc />
    public void SetHomeLauncherEnabled(bool enabled)
    {
    }

    /// <inheritdoc />
    public void OpenHomeSettings()
    {
    }
}
