using Erinnerfant.Models;
using Erinnerfant.Services.Phone;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Default <see cref="ICallHistory"/> (issues #69, #132): reads the device call log (<see cref="ICallLogSource"/>) while
/// Erinnerfant holds <c>ROLE_DIALER</c> and has <c>READ_CALL_LOG</c>, and falls back automatically to the calls
/// <see cref="ICallTracker"/> saved in <see cref="ICallTrackingStore"/> whenever the role is not held.
/// </summary>
public sealed class CallHistory : ICallHistory
{
    private readonly ICallTrackingStore _store;
    private readonly ICallDetectionAccess _access;
    private readonly IDefaultDialerService _dialer;
    private readonly ICallLogSource _callLogSource;

    /// <summary>
    /// Initializes a new instance of the <see cref="CallHistory"/> class.
    /// </summary>
    public CallHistory(
        ICallTrackingStore store,
        ICallDetectionAccess access,
        IDefaultDialerService? dialer = null,
        ICallLogSource? callLogSource = null)
    {
        _store = store;
        _access = access;
        _dialer = dialer ?? new UnsupportedDefaultDialerService();
        _callLogSource = callLogSource ?? new UnsupportedCallLogSource();
    }

    /// <inheritdoc />
    public bool IsSupported => _access.IsSupported || _callLogSource.IsSupported;

    /// <inheritdoc />
    public bool IsUsingDeviceCallLog => _dialer.IsDefaultDialer && _callLogSource.HasAccess;

    /// <inheritdoc />
    public bool HasAccess => IsUsingDeviceCallLog || (_access.IsSupported && _access.CanTrackCallState);

    /// <inheritdoc />
    public Task<IReadOnlyList<CallLogEntry>> GetRecentCallsAsync(int maxCount, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCount);

        if (IsUsingDeviceCallLog)
        {
            return _callLogSource.ReadRecentCallsAsync(maxCount, cancellationToken);
        }

        if (!_access.IsSupported || !_access.CanTrackCallState)
        {
            return Task.FromResult<IReadOnlyList<CallLogEntry>>(Array.Empty<CallLogEntry>());
        }

        IReadOnlyList<CallLogEntry> calls = _store.LoadHistory()
            .OrderByDescending(c => c.TimestampUtc)
            .Take(maxCount)
            .ToList();
        return Task.FromResult(calls);
    }
}
