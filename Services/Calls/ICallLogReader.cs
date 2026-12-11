using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Platform-specific read access to the device call log; only Android grants it, iOS keeps the call
/// history locked.
/// </summary>
public interface ICallLogReader
{
    /// <summary>Gets a value indicating whether the platform allows apps to read the call log at all.</summary>
    bool IsSupported { get; }

    /// <summary>Gets a value indicating whether the call log may be read now, i.e. the permission is granted.</summary>
    bool HasAccess { get; }

    /// <summary>Reads the newest call log entries, newest first.</summary>
    /// <param name="maxCount">Maximum number of entries to read.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The entries; empty if the call log is unsupported or access is not granted.</returns>
    Task<IReadOnlyList<CallLogEntry>> GetRecentCallsAsync(int maxCount, CancellationToken cancellationToken = default);
}
