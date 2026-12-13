using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// The calls Erinnerfant detected itself (issue #69): Android reports them through the call screening service and the
/// phone state, without access to the device call log. Other platforms detect no calls; they are entered manually there.
/// </summary>
public interface ICallHistory
{
    /// <summary>Gets a value indicating whether the platform can detect calls at all.</summary>
    bool IsSupported { get; }

    /// <summary>Gets a value indicating whether calls are detected now, i.e. the phone state may be read.</summary>
    bool HasAccess { get; }

    /// <summary>Gets the newest detected calls, newest first.</summary>
    /// <param name="maxCount">Maximum number of calls.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The calls; empty if detection is unsupported or not allowed.</returns>
    Task<IReadOnlyList<CallLogEntry>> GetRecentCallsAsync(int maxCount, CancellationToken cancellationToken = default);
}
