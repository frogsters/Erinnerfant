using Android.Content;
using AndroidX.Core.Content;
using Erinnerfant.Services.Clock;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Clock;

/// <summary>
/// <see cref="ISystemClockMonitor"/> on the system broadcasts <c>TIME_TICK</c>, <c>TIME_SET</c>, <c>TIMEZONE_CHANGED</c> and
/// <c>DATE_CHANGED</c>, which need no permission, plus <see cref="NotifyAppResumed"/> from the main activity. The receiver is
/// only registered while someone is subscribed.
/// </summary>
/// <remarks>
/// .NET timers count the monotonic clock, which stands still while the device sleeps; the broadcasts and the resume signal
/// therefore bring a shown clock back in step right after the screen is switched on again.
/// </remarks>
public sealed class AndroidSystemClockMonitor : ISystemClockMonitor
{
    private readonly object _lock = new();
    private readonly ILogger<AndroidSystemClockMonitor> _logger;
    private EventHandler? _timeChanged;
    private ClockReceiver? _receiver;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidSystemClockMonitor"/> class.
    /// </summary>
    public AndroidSystemClockMonitor(ILogger<AndroidSystemClockMonitor> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? TimeChanged
    {
        add
        {
            lock (_lock)
            {
                _timeChanged += value;
                if (_timeChanged is not null)
                {
                    Register();
                }
            }
        }

        remove
        {
            lock (_lock)
            {
                _timeChanged -= value;
                if (_timeChanged is null)
                {
                    Unregister();
                }
            }
        }
    }

    /// <summary>Called by the main activity when it returns to the foreground, e.g. after the screen was switched on.</summary>
    public void NotifyAppResumed() => Raise();

    private static Context Context => AndroidApplication.Context;

    private void Register()
    {
        if (_receiver is not null)
        {
            return;
        }

        try
        {
            var filter = new IntentFilter(Intent.ActionTimeTick);
            filter.AddAction(Intent.ActionTimeChanged);
            filter.AddAction(Intent.ActionTimezoneChanged);
            filter.AddAction(Intent.ActionDateChanged);
            var receiver = new ClockReceiver(OnBroadcast);
            ContextCompat.RegisterReceiver(Context, receiver, filter, ContextCompat.ReceiverNotExported);
            _receiver = receiver;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Registering for system clock broadcasts failed");
        }
    }

    private void Unregister()
    {
        if (_receiver is null)
        {
            return;
        }

        try
        {
            Context.UnregisterReceiver(_receiver);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unregistering from system clock broadcasts failed");
        }

        _receiver.Dispose();
        _receiver = null;
    }

    private void OnBroadcast(string? action)
    {
        // .NET caches the local time zone; without clearing it the clock would keep the old zone until the next start.
        if (action == Intent.ActionTimezoneChanged)
        {
            TimeZoneInfo.ClearCachedData();
            _logger.LogInformation("The system time zone changed");
        }
        else if (action == Intent.ActionTimeChanged)
        {
            _logger.LogInformation("The system time was set");
        }

        Raise();
    }

    private void Raise()
    {
        EventHandler? handlers;
        lock (_lock)
        {
            handlers = _timeChanged;
        }

        handlers?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Forwards the clock broadcasts with their action.</summary>
    private sealed class ClockReceiver : BroadcastReceiver
    {
        private readonly Action<string?> _received;

        public ClockReceiver(Action<string?> received)
        {
            _received = received;
        }

        public override void OnReceive(Context? context, Intent? intent) => _received(intent?.Action);
    }
}
