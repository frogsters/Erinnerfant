using Erinnerfant.Data;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Default <see cref="IContactCacheService"/> reading the <see cref="IContactRepository"/>.
/// </summary>
public sealed class ContactCacheService : IContactCacheService
{
    /// <summary>Snapshots younger than this are not refreshed again, e.g. when going back and forth quickly.</summary>
    public static readonly TimeSpan MinRefreshInterval = TimeSpan.FromSeconds(15);

    private readonly IContactRepository _contacts;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ContactCacheService> _logger;
    private readonly object _gate = new();
    private ContactCacheSnapshot? _current;
    private int _generation;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactCacheService"/> class.
    /// </summary>
    public ContactCacheService(IContactRepository contacts, TimeProvider timeProvider, ILogger<ContactCacheService> logger)
    {
        _contacts = contacts;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public ContactCacheSnapshot? Current
    {
        get
        {
            lock (_gate)
            {
                return _current;
            }
        }
    }

    /// <inheritdoc />
    public bool IsFresh => Current is { } snapshot && _timeProvider.GetUtcNow() - snapshot.LoadedAtUtc < MinRefreshInterval;

    /// <inheritdoc />
    public async Task<ContactCacheSnapshot> GetAsync() => Current ?? (await RefreshAsync().ConfigureAwait(false)).Snapshot;

    /// <inheritdoc />
    public async Task<ContactCacheRefresh> RefreshAsync()
    {
        int generation;
        lock (_gate)
        {
            generation = _generation;
        }

        var contacts = await _contacts.GetContactsAsync().ConfigureAwait(false);
        var snapshot = new ContactCacheSnapshot(contacts, _timeProvider.GetUtcNow());
        lock (_gate)
        {
            var previous = _current;
            var changed = previous is null || !HaveSameContent(previous.Contacts, contacts);

            // A load started before an invalidation may carry stale data: it is returned but not cached.
            if (generation == _generation)
            {
                _current = snapshot;
            }

            _logger.LogDebug("Contact cache refreshed with {Count} contacts (changed: {Changed})", contacts.Count, changed);
            return new ContactCacheRefresh(snapshot, changed);
        }
    }

    /// <inheritdoc />
    public void Invalidate()
    {
        lock (_gate)
        {
            _current = null;
            _generation++;
        }
    }

    /// <summary>Compares everything the start page shows of the contacts, in order.</summary>
    public static bool HaveSameContent(IReadOnlyList<SocialContact> left, IReadOnlyList<SocialContact> right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return left.Count == right.Count && left.Zip(right).All(pair => IsSame(pair.First, pair.Second));
    }

    private static bool IsSame(SocialContact a, SocialContact b) =>
        a.Id == b.Id
        && a.DisplayName == b.DisplayName
        && a.PhotoUri == b.PhotoUri
        && a.Group == b.Group
        && a.Importance == b.Importance
        && a.IsActive == b.IsActive
        && a.LastCalledAtUtc == b.LastCalledAtUtc
        && a.UpdatedAtUtc == b.UpdatedAtUtc;
}
