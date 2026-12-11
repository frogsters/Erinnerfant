namespace Erinnerfant.Services.Places;

/// <summary>
/// Watches the connections of the paired Bluetooth devices of all vehicles, the trigger for trips in a vehicle.
/// </summary>
public interface IBluetoothVehicleMonitor
{
    /// <summary>Gets a value indicating whether the platform can watch Bluetooth connections.</summary>
    bool IsSupported { get; }

    /// <summary>Raised when a watched device connects or disconnects; may be raised on any thread.</summary>
    event EventHandler<VehicleConnectionChangedEventArgs>? ConnectionChanged;

    /// <summary>Gets the paired devices the admin can choose the vehicle from; empty without access. Never throws.</summary>
    Task<IReadOnlyList<BluetoothDeviceInfo>> GetPairedDevicesAsync();

    /// <summary>Starts watching the devices with the given MAC addresses; replaces the devices watched before.</summary>
    /// <param name="deviceAddresses">The addresses of the vehicles' devices; at least one.</param>
    /// <exception cref="ArgumentException"><paramref name="deviceAddresses"/> is empty.</exception>
    void Start(IReadOnlyCollection<string> deviceAddresses);

    /// <summary>Stops watching; idempotent.</summary>
    void Stop();
}
