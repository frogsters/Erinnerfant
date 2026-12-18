using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>Stores the local copy of the device address book for the phone contacts (issue #146).</summary>
public interface IPhonebookCacheRepository
{
    /// <summary>Gets the state of the cache, or <c>null</c> if nothing was cached yet.</summary>
    Task<PhonebookCacheState?> GetStateAsync();

    /// <summary>Gets all cached contacts.</summary>
    Task<IReadOnlyList<PhonebookCacheEntry>> GetAllAsync();

    /// <summary>Replaces the whole cache with <paramref name="entries"/> and stores <paramref name="state"/>, in one transaction.</summary>
    Task ReplaceAllAsync(IReadOnlyCollection<PhonebookCacheEntry> entries, PhonebookCacheState state);

    /// <summary>
    /// Stores the changed contacts, removes the contacts whose row id is in <paramref name="deletedContactIds"/> and stores
    /// <paramref name="state"/>, in one transaction.
    /// </summary>
    Task ApplyChangesAsync(
        IReadOnlyCollection<PhonebookCacheEntry> changed,
        IReadOnlyCollection<long> deletedContactIds,
        PhonebookCacheState state);

    /// <summary>Deletes every cached contact and the state, e.g. when the permission to read contacts is missing.</summary>
    Task ClearAsync();
}
