using Android.Bluetooth;
using Android.Content;
using AndroidX.Core.Content;
using Erinnerfant.Services.Places;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Places;

/// <summary>
/// Watches the Bluetooth devices of the vehicles through the system's ACL connect and disconnect broadcasts.
/// The receiver lives as long as the process, which the tracking's foreground service keeps alive.
/// </summary>
/// <remarks>A device that is already connected when watching starts is only noticed at its next change.</remarks>
public sealed class AndroidBluetoothVehicleMonitor : IBluetoothVehicleMonitor
{
    private readonly ILocationPermissionService _permissions;
    private readonly ILogger<AndroidBluetoothVehicleMonitor> _logger;
    private readonly object _lock = new();
    private AclReceiver? _receiver;
    private HashSet<string> _deviceAddresses = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidBluetoothVehicleMonitor"/> class.
    /// </summary>
    public AndroidBluetoothVehicleMonitor(ILocationPermissionService permissions, ILogger<AndroidBluetoothVehicleMonitor> logger)
    {
        _permissions = permissions;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler<VehicleConnectionChangedEventArgs>? ConnectionChanged;

    /// <inheritdoc />
    public bool IsSupported => Adapter is not null;

    private static BluetoothAdapter? Adapter =>
        (AndroidApplication.Context.GetSystemService(Context.BluetoothService) as BluetoothManager)?.Adapter;

    /// <inheritdoc />
    public Task<IReadOnlyList<BluetoothDeviceInfo>> GetPairedDevicesAsync()
    {
        IReadOnlyList<BluetoothDeviceInfo> devices = [];
        try
        {
            if (_permissions.HasBluetoothAccess && Adapter?.BondedDevices is { } bonded)
            {
                devices = bonded
                    .Where(d => !string.IsNullOrEmpty(d.Address))
                    .Select(d => new BluetoothDeviceInfo(string.IsNullOrWhiteSpace(d.Name) ? d.Address! : d.Name, d.Address!))
                    .OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();
            }
        }
        catch (Java.Lang.SecurityException ex)
        {
            _logger.LogWarning(ex, "Paired Bluetooth devices are not accessible");
        }

        return Task.FromResult(devices);
    }

    /// <inheritdoc />
    public void Start(IReadOnlyCollection<string> deviceAddresses)
    {
        ArgumentNullException.ThrowIfNull(deviceAddresses);
        var addresses = new HashSet<string>(deviceAddresses.Where(a => !string.IsNullOrWhiteSpace(a)), StringComparer.OrdinalIgnoreCase);
        if (addresses.Count == 0)
        {
            throw new ArgumentException("At least one device address is required.", nameof(deviceAddresses));
        }

        lock (_lock)
        {
            _deviceAddresses = addresses;
            if (_receiver is not null)
            {
                return;
            }

            var filter = new IntentFilter();
            filter.AddAction(BluetoothDevice.ActionAclConnected);
            filter.AddAction(BluetoothDevice.ActionAclDisconnected);
            _receiver = new AclReceiver(this);
            ContextCompat.RegisterReceiver(AndroidApplication.Context, _receiver, filter, ContextCompat.ReceiverExported);
            _logger.LogInformation("Watching the Bluetooth devices of {Count} vehicle(s)", addresses.Count);
        }
    }

    /// <inheritdoc />
    public void Stop()
    {
        lock (_lock)
        {
            _deviceAddresses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (_receiver is null)
            {
                return;
            }

            AndroidApplication.Context.UnregisterReceiver(_receiver);
            _receiver.Dispose();
            _receiver = null;
        }
    }

    private void OnAclChanged(Intent intent)
    {
        var device = OperatingSystem.IsAndroidVersionAtLeast(33)
            ? intent.GetParcelableExtra(BluetoothDevice.ExtraDevice, Java.Lang.Class.FromType(typeof(BluetoothDevice))) as BluetoothDevice
            : GetDeviceBeforeAndroid13(intent);
        HashSet<string> watched;
        lock (_lock)
        {
            watched = _deviceAddresses;
        }

        if (device?.Address is not { } address || !watched.Contains(address))
        {
            return;
        }

        var isConnected = intent.Action == BluetoothDevice.ActionAclConnected;
        ConnectionChanged?.Invoke(this, new VehicleConnectionChangedEventArgs(address, isConnected));
    }

#pragma warning disable CA1422, CS0618 // The typed overload only exists from Android 13 on.
    private static BluetoothDevice? GetDeviceBeforeAndroid13(Intent intent) =>
        intent.GetParcelableExtra(BluetoothDevice.ExtraDevice) as BluetoothDevice;
#pragma warning restore CA1422, CS0618

    private sealed class AclReceiver : BroadcastReceiver
    {
        private readonly AndroidBluetoothVehicleMonitor _owner;

        public AclReceiver(AndroidBluetoothVehicleMonitor owner)
        {
            _owner = owner;
        }

        public override void OnReceive(Context? context, Intent? intent)
        {
            if (intent is not null)
            {
                _owner.OnAclChanged(intent);
            }
        }
    }
}
