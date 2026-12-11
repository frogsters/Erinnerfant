using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// <see cref="ICallLogReader"/> for platforms without call log access, e.g. iOS; calls are entered manually there.
/// </summary>
public sealed class UnsupportedCallLogReader : ICallLogReader
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public bool HasAccess => false;

    /// <inheritdoc />
    public Task<IReadOnlyList<CallLogEntry>> GetRecentCallsAsync(int maxCount, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CallLogEntry>>(Array.Empty<CallLogEntry>());
}
