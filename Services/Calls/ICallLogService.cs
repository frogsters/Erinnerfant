using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Use cases of the call integration: detecting new calls in the background, listing recent calls and
/// saving notes on calls as <see cref="Event"/>s with <see cref="EventSource.CallLog"/>.
/// </summary>
public interface ICallLogService
{
    /// <summary>Gets a value indicating whether the platform detects calls (Android only).</summary>
    bool IsCallLogSupported { get; }

    /// <summary>Gets a value indicating whether calls are detected now.</summary>
    bool HasCallLogAccess { get; }

    /// <summary>
    /// Looks for the newest completed conversation among the detected calls and shows the "Worum ging es?"
    /// notification if it is recent and has not been processed before. Never notifies twice for a call.
    /// </summary>
    Task<CallCheckResult> CheckForNewCallAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the recent completed conversations among the detected calls, newest first; empty without access.</summary>
    Task<IReadOnlyList<RecentCall>> GetRecentCallsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the record of a detected call, creating it if the call was not processed before.</summary>
    Task<CallRecord> TrackCallAsync(CallLogEntry entry);

    /// <summary>Gets a call with its person and existing note, or <c>null</c> if it does not exist.</summary>
    Task<CallNoteDraft?> GetCallNoteDraftAsync(Guid callRecordId);

    /// <summary>Gets the person whose name matches <paramref name="contactName"/> (ignoring case), or <c>null</c>.</summary>
    Task<Person?> FindPersonAsync(string? contactName);

    /// <summary>
    /// Saves what a call was about as an event linked to the call and to <paramref name="personId"/>, shown on
    /// the call in the diary; a second note on the same call replaces the first.
    /// </summary>
    /// <param name="callRecordId">The call, see <see cref="CallRecord.Id"/>.</param>
    /// <param name="personId">The person the call was with, or <c>null</c>.</param>
    /// <param name="note">What the call was about.</param>
    /// <exception cref="KeyNotFoundException">The call does not exist.</exception>
    Task<Event> SaveCallNoteAsync(Guid callRecordId, Guid? personId, string note);

    /// <summary>Records a call entered by hand and saves its note, see <see cref="SaveCallNoteAsync"/>.</summary>
    Task<Event> SaveManualCallNoteAsync(ManualCallNote note);

    /// <summary>
    /// Imports recent entries from the device call log retroactively into <see cref="CallRecord"/>s while Erinnerfant
    /// holds <c>ROLE_DIALER</c> (issue #132), without duplicating existing records or notifying about old calls.
    /// Returns <c>0</c> without reading the call log whenever the role is not held.
    /// </summary>
    Task<int> SyncCallHistoryAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs <see cref="CheckForNewCallAsync"/> for a detected call that could not be announced yet, e.g. while notifications
    /// were off, and imports retroactive device call history while <c>ROLE_DIALER</c> is held; called on app start and
    /// resume. Never throws.
    /// </summary>
    Task CheckPendingCallAsync();
}
