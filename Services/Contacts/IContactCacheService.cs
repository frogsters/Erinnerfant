namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Keeps the stored contacts in memory with the time they were loaded, so the start page shows them at once and
/// refreshes them in the background. Changes of the contacts invalidate the cache.
/// </summary>
public interface IContactCacheService
{
    /// <summary>Gets the cached contacts, or <c>null</c> before the first load and after <see cref="Invalidate"/>.</summary>
    ContactCacheSnapshot? Current { get; }

    /// <summary>Gets a value indicating whether <see cref="Current"/> is younger than the minimum refresh interval.</summary>
    bool IsFresh { get; }

    /// <summary>Gets the cached contacts, loading them first if nothing is cached.</summary>
    Task<ContactCacheSnapshot> GetAsync();

    /// <summary>Loads the contacts again and replaces the cache.</summary>
    /// <returns>The new snapshot and whether it differs from the previous one.</returns>
    Task<ContactCacheRefresh> RefreshAsync();

    /// <summary>Drops the cached contacts, e.g. after a contact was added, changed or deleted.</summary>
    void Invalidate();
}
