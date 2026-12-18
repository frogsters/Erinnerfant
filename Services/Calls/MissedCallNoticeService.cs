using Erinnerfant.Services.Apps;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Default <see cref="IMissedCallNoticeService"/> (issue #116).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>The count is the number of missed calls the call detection recorded since the hint was last cleared; without any,
/// the number of the phone app's missed-call notifications posted or updated since then.</item>
/// <item>The hint is cleared by a tap on it (<see cref="Acknowledge"/>), by an outgoing call, and when the phone app's last
/// missed-call notification disappears, e.g. because the user looked at the calls in the phone app or swiped it away.</item>
/// <item>It never expires on its own: a senior who did not notice the call for days should still see it.</item>
/// </list>
/// </remarks>
public sealed class MissedCallNoticeService : IMissedCallNoticeService
{
    /// <summary>At most this many missed calls are remembered.</summary>
    public const int Capacity = 99;

    private readonly object _gate = new();
    private readonly IMissedCallNoticeStore _store;
    private readonly IActiveNotificationSource _notifications;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MissedCallNoticeService> _logger;
    private MissedCallNoticeState _state;
    private bool _phoneAppShowedMissedCalls;

    /// <summary>
    /// Initializes a new instance of the <see cref="MissedCallNoticeService"/> class.
    /// </summary>
    public MissedCallNoticeService(
        IMissedCallNoticeStore store,
        IActiveNotificationSource notifications,
        TimeProvider timeProvider,
        ILogger<MissedCallNoticeService> logger)
    {
        _store = store;
        _notifications = notifications;
        _timeProvider = timeProvider;
        _logger = logger;
        _state = LoadState();
        _phoneAppShowedMissedCalls = CountNotifications(DateTime.MinValue) > 0;

        // Both are singletons, so the subscription does not outlive the service.
        _notifications.Changed += (_, _) => OnNotificationsChanged();
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public int Count
    {
        get
        {
            try
            {
                MissedCallNoticeState state;
                lock (_gate)
                {
                    state = _state;
                }

                return state.MissedAtUtc.Count > 0
                    ? state.MissedAtUtc.Count
                    : CountNotifications(state.ClearedAtUtc ?? DateTime.MinValue);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Counting the missed calls failed");
                return 0;
            }
        }
    }

    private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    /// <inheritdoc />
    public void RecordMissedCall(DateTime rangAtUtc)
    {
        Update("missed call", state =>
        {
            if (state.ClearedAtUtc is { } cleared && rangAtUtc <= cleared)
            {
                return state;
            }

            return state with
            {
                MissedAtUtc = state.MissedAtUtc.Append(rangAtUtc).Order().TakeLast(Capacity).ToList()
            };
        });
    }

    /// <inheritdoc />
    public void RecordOutgoingCall() => Clear("outgoing call");

    /// <inheritdoc />
    public void Acknowledge() => Clear("opened from the hint");

    private void Clear(string reason)
    {
        var now = UtcNow;
        Update(reason, _ => new MissedCallNoticeState([], now));
    }

    private void Update(string reason, Func<MissedCallNoticeState, MissedCallNoticeState> change)
    {
        try
        {
            lock (_gate)
            {
                _state = change(_state);
                _store.Save(_state);
            }

            _logger.LogInformation("Missed-call hint updated: {Reason}", reason);
            RaiseChanged();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Updating the missed-call hint failed: {Reason}", reason);
        }
    }

    private void OnNotificationsChanged()
    {
        if (!_notifications.IsConnected)
        {
            // A disconnected listener says nothing about the phone app; its notifications only stop counting.
            _phoneAppShowedMissedCalls = false;
            RaiseChanged();
            return;
        }

        var showsMissedCalls = CountNotifications(DateTime.MinValue) > 0;
        var disappeared = _phoneAppShowedMissedCalls && !showsMissedCalls;
        _phoneAppShowedMissedCalls = showsMissedCalls;
        if (disappeared)
        {
            Clear("missed-call notification of the phone app removed");
            return;
        }

        RaiseChanged();
    }

    private int CountNotifications(DateTime postedAfterUtc) =>
        _notifications.IsConnected
            ? _notifications.Notifications.Where(n => n.IsMissedCall && n.PostedAtUtc > postedAfterUtc).Sum(n => n.ItemCount)
            : 0;

    private MissedCallNoticeState LoadState()
    {
        try
        {
            return _store.Load();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Reading the missed-call hint failed");
            return MissedCallNoticeState.Empty;
        }
    }

    private void RaiseChanged()
    {
        try
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Handling a changed missed-call hint failed");
        }
    }
}
