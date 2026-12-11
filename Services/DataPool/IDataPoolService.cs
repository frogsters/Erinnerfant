namespace Erinnerfant.Services.DataPool;

/// <summary>
/// The shared, strictly read-only data pool: collects events, appointments, place visits, calls and contacts
/// into one chronological list. The diary timeline reads it, quizzes will build on it.
/// </summary>
/// <remarks>
/// The pool never throws because one source is unavailable, e.g. the device calendar without permission:
/// it leaves that source out and reports it in <see cref="DataPoolResult.FailedSources"/>.
/// </remarks>
public interface IDataPoolService
{
    /// <summary>Gets the entries of one local day in chronological order.</summary>
    /// <param name="day">The local calendar day.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<DataPoolResult> GetDayAsync(DateOnly day, CancellationToken cancellationToken = default);

    /// <summary>Gets the entries of a period of days in chronological order.</summary>
    /// <param name="range">The local days to read.</param>
    /// <param name="sources">The sources to read, or <c>null</c> for all.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<DataPoolResult> GetEntriesAsync(
        DataPoolRange range,
        IReadOnlyCollection<DataPoolSourceKind>? sources = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the summaries of all social contacts, active and inactive, ordered by name; empty while the contact
    /// groups are disabled or unreadable.
    /// </summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<IReadOnlyList<DataPoolContact>> GetContactsAsync(CancellationToken cancellationToken = default);
}
