namespace Erinnerfant.Services.Kiosk;

/// <summary><see cref="IKioskStatusProvider"/> for platforms without the kiosk mode.</summary>
public sealed class UnsupportedKioskStatusProvider : IKioskStatusProvider
{
    /// <inheritdoc />
    public event EventHandler? Changed
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public KioskDeviceStatus Read() => KioskDeviceStatus.Unknown;

    /// <inheritdoc />
    public void StartMonitoring()
    {
    }

    /// <inheritdoc />
    public void StopMonitoring()
    {
    }
}
