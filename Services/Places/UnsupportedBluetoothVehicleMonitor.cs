namespace Erinnerfant.Services.Places;

/// <summary>
/// <see cref="IBluetoothVehicleMonitor"/> for platforms without Bluetooth connection events; never reports a vehicle.
/// </summary>
public sealed class UnsupportedBluetoothVehicleMonitor : IBluetoothVehicleMonitor
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public event EventHandler<VehicleConnectionChangedEventArgs>? ConnectionChanged
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<BluetoothDeviceInfo>> GetPairedDevicesAsync() =>
        Task.FromResult<IReadOnlyList<BluetoothDeviceInfo>>(Array.Empty<BluetoothDeviceInfo>());

    /// <inheritdoc />
    public void Start(IReadOnlyCollection<string> deviceAddresses)
    {
    }

    /// <inheritdoc />
    public void Stop()
    {
    }
}
