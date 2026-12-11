namespace Erinnerfant.Services.Places;

/// <summary>
/// Asks for the runtime permissions of the location tracking. Android 11+ only grants background
/// location after foreground location, on a separate system page, so the requests are split.
/// </summary>
public interface ILocationPermissionService
{
    /// <summary>Gets the location access granted now.</summary>
    LocationPermissionState GetState();

    /// <summary>Gets a value indicating whether connected Bluetooth devices may be seen (Android 12+ <c>BLUETOOTH_CONNECT</c>).</summary>
    bool HasBluetoothAccess { get; }

    /// <summary>Requests precise location while the app is in use. Never throws.</summary>
    Task<LocationPermissionState> RequestForegroundAsync();

    /// <summary>
    /// Requests background location ("Immer zulassen"); the app must have explained why before. Requires
    /// foreground location. Never throws.
    /// </summary>
    Task<LocationPermissionState> RequestBackgroundAsync();

    /// <summary>Requests access to the paired and connected Bluetooth devices. Never throws.</summary>
    Task<bool> RequestBluetoothAsync();
}
