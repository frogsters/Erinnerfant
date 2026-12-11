namespace Erinnerfant.Services.Places;

/// <summary>
/// Watches the connection of the vehicle's paired Bluetooth device, the trigger for trips in the vehicle.
/// </summary>
public interface IBluetoothVehicleMonitor
{
    /// <summary>Gets a value indicating whether the platform can watch Bluetooth connections.</summary>
    bool IsSupported { get; }

    /// <summary>Raised when the watched device connects or disconnects; may be raised on any thread.</summary>
    event EventHandler<VehicleConnectionChangedEventArgs>? ConnectionChanged;

    /// <summary>Gets the paired devices the admin can choose the vehicle from; empty without access. Never throws.</summary>
    Task<IReadOnlyList<BluetoothDeviceInfo>> GetPairedDevicesAsync();

    /// <summary>Starts watching the device with <paramref name="deviceAddress"/>; replaces an earlier device.</summary>
    void Start(string deviceAddress);

    /// <summary>Stops watching; idempotent.</summary>
    void Stop();
}
