namespace Erinnerfant.Services.Places;

/// <summary>A paired Bluetooth device, e.g. the car's hands-free system.</summary>
/// <param name="Name">Display name of the device.</param>
/// <param name="Address">MAC address identifying the device.</param>
public sealed record BluetoothDeviceInfo(string Name, string Address);

/// <summary>Event data of <see cref="IBluetoothVehicleMonitor.ConnectionChanged"/>.</summary>
public sealed class VehicleConnectionChangedEventArgs : EventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="VehicleConnectionChangedEventArgs"/> class.
    /// </summary>
    public VehicleConnectionChangedEventArgs(string deviceAddress, bool isConnected)
    {
        DeviceAddress = deviceAddress;
        IsConnected = isConnected;
    }

    /// <summary>Gets the MAC address of the device that changed, which belongs to one vehicle.</summary>
    public string DeviceAddress { get; }

    /// <summary>Gets a value indicating whether the device connected (the senior is in the vehicle) or disconnected.</summary>
    public bool IsConnected { get; }
}
