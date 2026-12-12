using Android.Content;
using Android.Media;
using Android.Net;
using Android.OS;
using AndroidX.Core.Content;
using Erinnerfant.Services.Kiosk;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// <see cref="IKioskStatusProvider"/> on <see cref="ConnectivityManager"/>, <see cref="BatteryManager"/> and
/// <see cref="AudioManager"/>. Needs no permission besides the existing <c>ACCESS_NETWORK_STATE</c>.
/// </summary>
public sealed class AndroidKioskStatusProvider : IKioskStatusProvider
{
    private readonly object _lock = new();
    private ChangeReceiver? _receiver;
    private DefaultNetworkCallback? _networkCallback;

    /// <inheritdoc />
    public event EventHandler? Changed;

    private static Context Context => AndroidApplication.Context;

    /// <inheritdoc />
    public KioskDeviceStatus Read()
    {
        var battery = Context.GetSystemService(Context.BatteryService) as BatteryManager;
        var capacity = battery?.GetIntProperty((int)BatteryProperty.Capacity) ?? int.MinValue;
        return new KioskDeviceStatus(
            ReadNetwork(),
            capacity is >= 0 and <= 100 ? capacity : null,
            battery?.IsCharging ?? false,
            ReadRinger());
    }

    /// <inheritdoc />
    public void StartMonitoring()
    {
        lock (_lock)
        {
            if (_receiver is not null)
            {
                return;
            }

            var filter = new IntentFilter(Intent.ActionBatteryChanged);
            filter.AddAction(Intent.ActionPowerConnected);
            filter.AddAction(Intent.ActionPowerDisconnected);
            filter.AddAction(AudioManager.RingerModeChangedAction);
            _receiver = new ChangeReceiver(RaiseChanged);
            ContextCompat.RegisterReceiver(Context, _receiver, filter, ContextCompat.ReceiverNotExported);

            if (Context.GetSystemService(Context.ConnectivityService) is ConnectivityManager connectivity)
            {
                _networkCallback = new DefaultNetworkCallback(RaiseChanged);
                connectivity.RegisterDefaultNetworkCallback(_networkCallback);
            }
        }
    }

    /// <inheritdoc />
    public void StopMonitoring()
    {
        lock (_lock)
        {
            if (_receiver is not null)
            {
                Context.UnregisterReceiver(_receiver);
                _receiver.Dispose();
                _receiver = null;
            }

            if (_networkCallback is not null)
            {
                (Context.GetSystemService(Context.ConnectivityService) as ConnectivityManager)?.UnregisterNetworkCallback(_networkCallback);
                _networkCallback.Dispose();
                _networkCallback = null;
            }
        }
    }

    private static KioskNetworkKind ReadNetwork()
    {
        if (Context.GetSystemService(Context.ConnectivityService) is not ConnectivityManager connectivity
            || connectivity.ActiveNetwork is not { } network
            || connectivity.GetNetworkCapabilities(network) is not { } capabilities
            || !capabilities.HasCapability(NetCapability.Internet))
        {
            return KioskNetworkKind.Offline;
        }

        return capabilities.HasTransport(TransportType.Wifi) ? KioskNetworkKind.Wifi
            : capabilities.HasTransport(TransportType.Cellular) ? KioskNetworkKind.Cellular
            : KioskNetworkKind.Other;
    }

    private static KioskRingerMode ReadRinger() =>
        (Context.GetSystemService(Context.AudioService) as AudioManager)?.RingerMode switch
        {
            RingerMode.Silent => KioskRingerMode.Silent,
            RingerMode.Vibrate => KioskRingerMode.Vibrate,
            _ => KioskRingerMode.Normal
        };

    private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

    /// <summary>Forwards battery, charger and ringer broadcasts.</summary>
    private sealed class ChangeReceiver : BroadcastReceiver
    {
        private readonly Action _changed;

        public ChangeReceiver(Action changed)
        {
            _changed = changed;
        }

        public override void OnReceive(Context? context, Intent? intent) => _changed();
    }

    /// <summary>Forwards changes of the default network.</summary>
    private sealed class DefaultNetworkCallback : ConnectivityManager.NetworkCallback
    {
        private readonly Action _changed;

        public DefaultNetworkCallback(Action changed)
        {
            _changed = changed;
        }

        public override void OnAvailable(Network network) => _changed();

        public override void OnLost(Network network) => _changed();

        public override void OnCapabilitiesChanged(Network network, NetworkCapabilities networkCapabilities) => _changed();
    }
}
