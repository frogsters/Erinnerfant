namespace Erinnerfant.Services.Kiosk;

/// <summary>
/// Platform access for the kiosk status bar (issue #50): connection, battery and ringer mode, all readable without
/// extra permissions. Members may throw; <see cref="IKioskStatusService"/> guards and logs every call.
/// </summary>
public interface IKioskStatusProvider
{
    /// <summary>Raised, possibly on a background thread, when the device reports a change.</summary>
    event EventHandler? Changed;

    /// <summary>Reads the current device state.</summary>
    KioskDeviceStatus Read();

    /// <summary>Starts listening for device changes while the app is in the foreground.</summary>
    void StartMonitoring();

    /// <summary>Stops listening for device changes.</summary>
    void StopMonitoring();
}
