using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Default <see cref="ICallHistory"/>: the finished calls the <see cref="ICallTracker"/> saved in the
/// <see cref="ICallTrackingStore"/>.
/// </summary>
public sealed class CallHistory : ICallHistory
{
    private readonly ICallTrackingStore _store;
    private readonly ICallDetectionAccess _access;

    /// <summary>
    /// Initializes a new instance of the <see cref="CallHistory"/> class.
    /// </summary>
    public CallHistory(ICallTrackingStore store, ICallDetectionAccess access)
    {
        _store = store;
        _access = access;
    }

    /// <inheritdoc />
    public bool IsSupported => _access.IsSupported;

    /// <inheritdoc />
    public bool HasAccess => _access.IsSupported && _access.CanTrackCallState;

    /// <inheritdoc />
    public Task<IReadOnlyList<CallLogEntry>> GetRecentCallsAsync(int maxCount, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCount);
        if (!HasAccess)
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
