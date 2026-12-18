using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Unified source of recent calls (issues #69, #132): while Erinnerfant holds the default phone app role
/// (<c>ROLE_DIALER</c>) with <c>READ_CALL_LOG</c>, entries come from the device call log; otherwise Erinnerfant falls back
/// automatically to its own call screening and phone-state detection without ever touching the device call log.
/// </summary>
public interface ICallHistory
{
    /// <summary>Gets a value indicating whether the platform can provide call history at all.</summary>
    bool IsSupported { get; }

    /// <summary>Gets a value indicating whether calls can be read right now (via device call log or call detection).</summary>
    bool HasAccess { get; }

    /// <summary>
    /// Gets a value indicating whether the device call log is currently active (requires <c>ROLE_DIALER</c> and
    /// <c>READ_CALL_LOG</c>).
    /// </summary>
    bool IsUsingDeviceCallLog => false;

    /// <summary>Gets the newest calls, newest first.</summary>
    /// <param name="maxCount">Maximum number of calls.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The calls; empty if unsupported or not allowed.</returns>
    Task<IReadOnlyList<CallLogEntry>> GetRecentCallsAsync(int maxCount, CancellationToken cancellationToken = default);
}
