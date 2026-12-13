using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Persists the state of the <see cref="CallTracker"/> (issue #69). Android may start a new process for every phone state
/// broadcast, so the running call and the finished calls must survive the process.
/// </summary>
public interface ICallTrackingStore
{
    /// <summary>Gets the call in progress, or <c>null</c> if there is none.</summary>
    CallSession? LoadSession();

    /// <summary>Saves the call in progress; <c>null</c> removes it.</summary>
    void SaveSession(CallSession? session);

    /// <summary>Gets the finished calls in any order.</summary>
    IReadOnlyList<CallLogEntry> LoadHistory();

    /// <summary>Replaces the finished calls.</summary>
    void SaveHistory(IReadOnlyList<CallLogEntry> calls);
}
