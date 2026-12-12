using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Kiosk;

/// <summary>
/// <see cref="IKioskStatusService"/> polling the kiosk state and the clock while the app is in the foreground and
/// refreshing at once on device changes. <see cref="Changed"/> is only raised when the shown state differs.
/// </summary>
public sealed class KioskStatusService : IKioskStatusService
{
    /// <summary>Interval of the poll; Android reports no event when the pinning starts or ends.</summary>
    public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    private readonly IKioskService _kiosk;
    private readonly IKioskStatusProvider _provider;
    private readonly TimeProvider _time;
    private readonly ILogger<KioskStatusService> _logger;
    private readonly object _lock = new();
    private ITimer? _timer;
    private KioskStatusPresentation? _current;

    /// <summary>
    /// Initializes a new instance of the <see cref="KioskStatusService"/> class.
    /// </summary>
    public KioskStatusService(IKioskService kiosk, IKioskStatusProvider provider, TimeProvider time, ILogger<KioskStatusService> logger)
    {
        _kiosk = kiosk;
        _provider = provider;
        _time = time;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public bool IsVisible => Current is not null;

    /// <inheritdoc />
    public KioskStatusPresentation? Current
    {
        get
        {
            lock (_lock)
            {
                return _current;
            }
        }
    }

    /// <inheritdoc />
    public void Start()
    {
        lock (_lock)
        {
            if (_timer is not null)
            {
                return;
            }

            _timer = _time.CreateTimer(_ => OnTick(), null, PollInterval, Timeout.InfiniteTimeSpan);
        }

        _provider.Changed += OnDeviceChanged;
        Guard(_provider.StartMonitoring, "Starting the device monitoring");
        Refresh();
    }

    /// <inheritdoc />
    public void Stop()
    {
        lock (_lock)
        {
            if (_timer is null)
            {
                return;
            }

            _timer.Dispose();
            _timer = null;
        }

        _provider.Changed -= OnDeviceChanged;
        Guard(_provider.StopMonitoring, "Stopping the device monitoring");
    }

    /// <inheritdoc />
    public void Refresh()
    {
        var next = _kiosk.IsActive ? KioskStatusFormatter.Format(ReadSnapshot()) : null;
        lock (_lock)
        {
            if (next == _current)
            {
                return;
            }

            _current = next;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnDeviceChanged(object? sender, EventArgs e) => Refresh();

    private void OnTick()
    {
        Refresh();

        // Re-armed after each tick, so a slow refresh never piles up ticks.
        lock (_lock)
        {
            _timer?.Change(PollInterval, Timeout.InfiniteTimeSpan);
        }
    }

    private KioskStatusSnapshot ReadSnapshot()
    {
        var device = KioskDeviceStatus.Unknown;
        try
        {
            device = _provider.Read();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading the device state for the kiosk status bar failed");
        }

        return KioskStatusSnapshot.Create(_time.GetLocalNow().DateTime, device);
    }

    private void Guard(Action action, string operation)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "{Operation} failed", operation);
        }
    }
}
