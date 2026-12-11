using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence for processed phone calls, see <see cref="CallRecord"/>.
/// </summary>
public interface ICallRecordRepository
{
    /// <summary>Gets a call by id, or <c>null</c> if it does not exist.</summary>
    Task<CallRecord?> GetAsync(Guid id);

    /// <summary>Gets the call read from the device call log entry <paramref name="externalCallId"/>, or <c>null</c>.</summary>
    Task<CallRecord?> GetByExternalIdAsync(string externalCallId);

    /// <summary>Gets the calls read from the given device call log entries, keyed by their external id.</summary>
    Task<IReadOnlyDictionary<string, CallRecord>> GetByExternalIdsAsync(IEnumerable<string> externalCallIds);

    /// <summary>
    /// Inserts <paramref name="record"/> unless a record with the same <see cref="CallRecord.ExternalCallId"/>
    /// exists; atomic, so concurrent background checks cannot process a call twice.
    /// </summary>
    /// <returns><c>true</c> if the record was inserted, <c>false</c> if the call was already known.</returns>
    Task<bool> TryAddAsync(CallRecord record);

    /// <summary>Gets the calls that started at or after <paramref name="fromUtc"/>, oldest first.</summary>
    Task<IReadOnlyList<CallRecord>> GetSinceAsync(DateTime fromUtc);

    /// <summary>Gets the calls that started in [<paramref name="fromUtc"/>, <paramref name="toUtc"/>), oldest first.</summary>
    Task<IReadOnlyList<CallRecord>> GetBetweenAsync(DateTime fromUtc, DateTime toUtc);

    /// <summary>Inserts or updates a call.</summary>
    Task SaveAsync(CallRecord record);
}
