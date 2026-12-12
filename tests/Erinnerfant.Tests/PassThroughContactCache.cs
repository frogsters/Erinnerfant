using Erinnerfant.Services.Contacts;

namespace Erinnerfant.Tests;

/// <summary>Contact cache that never caches: every load reads the given contact service, as before the cache existed.</summary>
internal sealed class PassThroughContactCache(IContactService contacts) : IContactCacheService
{
    public ContactCacheSnapshot? Current => null;

    public bool IsFresh => false;

    public async Task<ContactCacheSnapshot> GetAsync() => new(await contacts.GetContactsAsync(), DateTimeOffset.UtcNow);

    public async Task<ContactCacheRefresh> RefreshAsync() => new(await GetAsync(), true);

    public void Invalidate()
    {
    }
}
