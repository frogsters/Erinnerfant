using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Phone;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>The SQLite cache of the phone contacts with its delta refresh (issue #146, step 2).</summary>
public sealed class Issue146PhonebookCacheTests : IAsyncLifetime
{
    private readonly TestDatabase _db = new();
    private readonly FakeDeviceContactReader _reader = new();
    private readonly FakeChangeReader _changes = new();
    private PhonebookCacheRepository _cache = null!;

    public Task InitializeAsync()
    {
        _cache = new PhonebookCacheRepository(_db.Provider);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    private PhonebookService CreateService() =>
        new(_reader, new FakeDeviceContactWriter(), new FakeContactPermissionService(_reader, new FakeDeviceContactWriter()), _cache, _changes, NullLogger<PhonebookService>.Instance);

    private static CachedDeviceContact Contact(string id, long contactId, string name, long updated, params string[] numbers) =>
        new(new DeviceContact(id, name, numbers, null, $"content://thumb/{id}"), contactId, updated);

    [Fact]
    public async Task TheCache_StoresAndClearsContacts()
    {
        await _cache.ReplaceAllAsync(
            [new PhonebookCacheEntry { LookupKey = "a", ContactId = 1, DisplayName = "Anna", PhoneNumbersJson = "[\"0664 1\"]" }],
            new PhonebookCacheState { IsComplete = true, LastUpdatedTimestamp = 5, LastCheckedDeviceTime = 6 });

        Assert.Equal("Anna", Assert.Single(await _cache.GetAllAsync()).DisplayName);
        Assert.Equal(5, (await _cache.GetStateAsync())!.LastUpdatedTimestamp);

        await _cache.ApplyChangesAsync(
            [new PhonebookCacheEntry { LookupKey = "b", ContactId = 2, DisplayName = "Berta" }],
            [1],
            new PhonebookCacheState { IsComplete = true });
        Assert.Equal(["Berta"], (await _cache.GetAllAsync()).Select(e => e.DisplayName));

        await _cache.ClearAsync();
        Assert.Empty(await _cache.GetAllAsync());
        Assert.Null(await _cache.GetStateAsync());
    }

    [Fact]
    public async Task TheFirstRead_FillsTheCache_AndANewServiceShowsItWithoutReadingTheAddressBook()
    {
        _changes.All = [Contact("a", 1, "Anna", 10, "0664 1234567"), Contact("b", 2, "Berta", 20, "0699 7654321")];
        var first = CreateService();
        Assert.Equal(["Anna", "Berta"], (await first.GetEntriesAsync()).Select(e => e.DisplayName));
        Assert.Equal(1, _changes.FullReads);
        Assert.Equal(2, (await _cache.GetAllAsync()).Count);

        var restarted = CreateService();
        var entries = await restarted.GetEntriesAsync();
        Assert.Equal(["Anna", "Berta"], entries.Select(e => e.DisplayName));
        Assert.Equal("content://thumb/a", entries[0].PhotoUri);
        await restarted.BackgroundRefresh;

        // The background check only asked for changes.
        Assert.Equal(1, _changes.FullReads);
        Assert.Equal(1, _changes.DeltaReads);
    }

    [Fact]
    public async Task TheBackgroundDelta_AppliesChangedAndDeletedContacts_AndReportsTheChange()
    {
        _changes.All = [Contact("a", 1, "Anna", 10, "0664 1234567"), Contact("b", 2, "Berta", 20, "0699 7654321")];
        await CreateService().GetEntriesAsync();

        _changes.Changes = new DeviceContactChanges(
            [Contact("c", 3, "Clara", 30, "0676 1112223"), Contact("a", 1, "Anna Neu", 40, "0664 1234567")],
            [2],
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        var restarted = CreateService();
        var changed = 0;
        restarted.Changed += (_, _) => changed++;

        Assert.Equal(["Anna", "Berta"], (await restarted.GetEntriesAsync()).Select(e => e.DisplayName));
        await restarted.BackgroundRefresh;

        Assert.Equal(["Anna Neu", "Clara"], (await restarted.GetEntriesAsync()).Select(e => e.DisplayName));
        Assert.Equal(1, changed);
        Assert.Equal(20, _changes.LastSinceUpdated);
        Assert.Equal(["Anna Neu", "Clara"], (await _cache.GetAllAsync()).Select(e => e.DisplayName).Order());
    }

    [Fact]
    public async Task WithoutTheContactsPermission_TheCacheIsCleared()
    {
        _changes.All = [Contact("a", 1, "Anna", 10, "0664 1234567")];
        await CreateService().GetEntriesAsync();
        Assert.NotNull(await _cache.GetStateAsync());

        _reader.HasAccess = false;
        var restarted = CreateService();
        Assert.Empty(await restarted.GetEntriesAsync());

        Assert.Empty(await _cache.GetAllAsync());
        Assert.Null(await _cache.GetStateAsync());
    }

    private sealed class FakeChangeReader : IDeviceContactChangeReader
    {
        public List<CachedDeviceContact> All { get; set; } = [];

        public DeviceContactChanges Changes { get; set; } = new([], [], DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());

        public int FullReads { get; private set; }

        public int DeltaReads { get; private set; }

        public long LastSinceUpdated { get; private set; }

        public bool SupportsDelta => true;

        public Task<(IReadOnlyList<CachedDeviceContact> Contacts, long DeviceTime)> ReadAllAsync(CancellationToken cancellationToken = default)
        {
            FullReads++;
            return Task.FromResult<(IReadOnlyList<CachedDeviceContact>, long)>((All, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
        }

        public Task<DeviceContactChanges> ReadChangesAsync(long sinceUpdatedTimestamp, long sinceDeletedTime, CancellationToken cancellationToken = default)
        {
            DeltaReads++;
            LastSinceUpdated = sinceUpdatedTimestamp;
            return Task.FromResult(Changes);
        }

        public IDisposable? ObserveChanges(Action onChanged) => null;
    }
}
