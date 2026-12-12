using Erinnerfant.Models;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class ContactSyncServiceTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    private readonly TestDatabase _db = new();
    private readonly FixedTimeProvider _time = new(Now);
    private readonly FakeDeviceContactReader _reader = new();
    private readonly FakeCallLogReader _callLog = new();
    private readonly FeatureFlagService _features;
    private readonly ContactSyncService _service;

    public ContactSyncServiceTests()
    {
        _features = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
        var tracker = new ContactCallTracker(_db.Contacts, _db.Calls, _callLog, new FakeSettingsService(), _time, NullLogger<ContactCallTracker>.Instance);
        _service = new ContactSyncService(_reader, _db.Contacts, tracker, _features, _time, new ContactCacheService(_db.Contacts, _time, NullLogger<ContactCacheService>.Instance), NullLogger<ContactSyncService>.Instance);
    }

    public Task InitializeAsync() => _features.InitializeAsync();

    public async Task DisposeAsync()
    {
        _features.Dispose();
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task Sync_ImportsNewContactsActiveWithoutGroupAndUnmarked()
    {
        _reader.Contacts.Add(new DeviceContact("1", " Mama ", ["+43 664 1234567", "01 5123456", "+43 664 1234567", " "], " mama@example.at ", "content://photo/1"));
        _reader.Contacts.Add(new DeviceContact("2", "Papa", []));

        var result = await _service.SyncAsync();

        Assert.Equal(new ContactSyncResult(ContactSyncStatus.Completed, Added: 2), result);
        var contacts = await _db.Contacts.GetContactsAsync();
        var mama = contacts[0];
        Assert.Equal("Mama", mama.DisplayName);
        Assert.Equal("1", mama.DeviceContactId);
        Assert.Equal("mama@example.at", mama.Email);
        Assert.Equal("content://photo/1", mama.PhotoUri);
        Assert.True(mama.IsActive);
        Assert.Null(mama.Group);
        Assert.Equal(ContactImportance.Unmarked, mama.Importance);
        Assert.Equal(Now.UtcDateTime, mama.CreatedAtUtc);
        Assert.Equal(Now.UtcDateTime, mama.UpdatedAtUtc);

        var numbers = await _db.Contacts.GetPhoneNumbersAsync(mama.Id);
        Assert.Equal(new[] { "+43 664 1234567", "01 5123456" }, numbers.Select(n => n.Number).Order());
        Assert.Contains(numbers, n => n.MatchKey == "1234567");
        Assert.Empty(await _db.Contacts.GetPhoneNumbersAsync(contacts[1].Id));
    }

    [Fact]
    public async Task Sync_SkipsContactsWithoutIdOrNameAndDuplicates()
    {
        _reader.Contacts.Add(new DeviceContact("", "Ohne Id", []));
        _reader.Contacts.Add(new DeviceContact("1", " ", []));
        _reader.Contacts.Add(new DeviceContact("2", " ", ["0664 7654321"]));
        _reader.Contacts.Add(new DeviceContact("3", "Anna", []));
        _reader.Contacts.Add(new DeviceContact("3", "Anna doppelt", []));

        var result = await _service.SyncAsync();

        Assert.Equal(2, result.Added);
        Assert.Equal(new[] { "0664 7654321", "Anna" }, (await _db.Contacts.GetContactsAsync()).Select(c => c.DisplayName));
    }

    [Fact]
    public async Task Sync_UpdatesChangedContactsAndKeepsGroupImportanceAndLastCall()
    {
        _reader.Contacts.Add(new DeviceContact("1", "Mama", ["0664 1234567"]));
        _reader.Contacts.Add(new DeviceContact("2", "Papa", ["0676 7654321"]));
        await _service.SyncAsync();
        var mama = await ClassifyAsync("1", ContactGroup.Family, ContactImportance.Heart, lastCalled: Now.UtcDateTime.AddDays(-2));
        _time.Now = Now.AddDays(1);

        _reader.Contacts[0] = new DeviceContact("1", "Mama Maria", ["0699 1111111"], "maria@example.at");
        var result = await _service.SyncAsync();

        Assert.Equal(new ContactSyncResult(ContactSyncStatus.Completed, Updated: 1), result);
        var stored = (await _db.Contacts.GetContactAsync(mama.Id))!;
        Assert.Equal("Mama Maria", stored.DisplayName);
        Assert.Equal("maria@example.at", stored.Email);
        Assert.Equal(ContactGroup.Family, stored.Group);
        Assert.Equal(ContactImportance.Heart, stored.Importance);
        Assert.Equal(Now.UtcDateTime.AddDays(-2), stored.LastCalledAtUtc);
        Assert.Equal(Now.UtcDateTime, stored.CreatedAtUtc);
        Assert.Equal(Now.UtcDateTime.AddDays(1), stored.UpdatedAtUtc);
        Assert.Equal("0699 1111111", Assert.Single(await _db.Contacts.GetPhoneNumbersAsync(mama.Id)).Number);
    }

    [Fact]
    public async Task Sync_WithoutChanges_WritesNothing()
    {
        _reader.Contacts.Add(new DeviceContact("1", "Mama", ["0664 1234567", "01 5123456"]));
        await _service.SyncAsync();
        _time.Now = Now.AddDays(1);
        _reader.Contacts[0] = new DeviceContact("1", "Mama", ["01 5123456", "0664 1234567"]);

        var result = await _service.SyncAsync();

        Assert.Equal(new ContactSyncResult(ContactSyncStatus.Completed), result);
        Assert.Equal(Now.UtcDateTime, Assert.Single(await _db.Contacts.GetContactsAsync()).UpdatedAtUtc);
    }

    [Fact]
    public async Task Sync_MissingContact_IsMarkedInactiveAndKeepsGroupImportanceAndNumbers()
    {
        _reader.Contacts.Add(new DeviceContact("1", "Mama", ["0664 1234567"]));
        _reader.Contacts.Add(new DeviceContact("2", "Papa", []));
        await _service.SyncAsync();
        var mama = await ClassifyAsync("1", ContactGroup.Family, ContactImportance.Heart);

        _reader.Contacts.RemoveAt(0);
        var result = await _service.SyncAsync();

        Assert.Equal(new ContactSyncResult(ContactSyncStatus.Completed, Deactivated: 1), result);
        var stored = (await _db.Contacts.GetContactAsync(mama.Id))!;
        Assert.False(stored.IsActive);
        Assert.Equal(ContactGroup.Family, stored.Group);
        Assert.Equal(ContactImportance.Heart, stored.Importance);
        Assert.Single(await _db.Contacts.GetPhoneNumbersAsync(mama.Id));
        Assert.Equal(2, (await _db.Contacts.GetContactsAsync()).Count);

        Assert.Equal(new ContactSyncResult(ContactSyncStatus.Completed), await _service.SyncAsync());
    }

    [Fact]
    public async Task Sync_ReappearingContact_IsReactivatedWithGroupAndImportance()
    {
        _reader.Contacts.Add(new DeviceContact("1", "Mama", ["0664 1234567"]));
        await _service.SyncAsync();
        var mama = await ClassifyAsync("1", ContactGroup.Friends, ContactImportance.Star);
        _reader.Contacts.Clear();
        await _service.SyncAsync();

        _reader.Contacts.Add(new DeviceContact("1", "Mama", ["0664 1234567"]));
        var result = await _service.SyncAsync();

        Assert.Equal(new ContactSyncResult(ContactSyncStatus.Completed, Reactivated: 1), result);
        var stored = (await _db.Contacts.GetContactAsync(mama.Id))!;
        Assert.True(stored.IsActive);
        Assert.Equal(ContactGroup.Friends, stored.Group);
        Assert.Equal(ContactImportance.Star, stored.Importance);
        Assert.Single(await _db.Contacts.GetContactsAsync());
    }

    [Fact]
    public async Task Sync_NewContacts_GetTheirLastCallFromStoredCallsAndTheCallLog()
    {
        await _db.Calls.SaveAsync(new CallRecord { Id = Guid.NewGuid(), PhoneNumber = "+43 664 1234567", TimestampUtc = Now.UtcDateTime.AddDays(-20) });
        _callLog.Entries.Add(new CallLogEntry { ExternalCallId = "1", PhoneNumber = "06641234567", DurationSeconds = 60, Direction = CallDirection.Incoming, TimestampUtc = Now.UtcDateTime.AddDays(-5) });
        _callLog.Entries.Add(new CallLogEntry { ExternalCallId = "2", PhoneNumber = "06641234567", Direction = CallDirection.Missed, TimestampUtc = Now.UtcDateTime.AddDays(-1) });
        _callLog.Entries.Add(new CallLogEntry { ExternalCallId = "3", PhoneNumber = "0676 7654321", DurationSeconds = 30, Direction = CallDirection.Outgoing, TimestampUtc = Now.UtcDateTime.AddDays(-2) });
        _reader.Contacts.Add(new DeviceContact("1", "Mama", ["0664 1234567"]));
        _reader.Contacts.Add(new DeviceContact("2", "Anna", ["0699 1111111"]));

        await _service.SyncAsync();

        var contacts = await _db.Contacts.GetContactsAsync();
        Assert.Null(contacts.Single(c => c.DisplayName == "Anna").LastCalledAtUtc);
        Assert.Equal(Now.UtcDateTime.AddDays(-5), contacts.Single(c => c.DisplayName == "Mama").LastCalledAtUtc);
    }

    [Fact]
    public async Task Sync_FeatureDisabled_DoesNotReadTheAddressBook()
    {
        await _features.SetFeatureEnabledAsync(FeatureNames.Contacts, false);

        var result = await _service.SyncAsync();

        Assert.Equal(ContactSyncStatus.FeatureDisabled, result.Status);
        Assert.Equal(0, _reader.ReadCount);
    }

    [Fact]
    public async Task Sync_UnsupportedOrWithoutPermission_DoesNotReadTheAddressBook()
    {
        _reader.HasAccess = false;
        Assert.Equal(ContactSyncStatus.NoAccess, (await _service.SyncAsync()).Status);
        Assert.False(_service.HasAccess);

        _reader.IsSupported = false;
        Assert.Equal(ContactSyncStatus.Unsupported, (await _service.SyncAsync()).Status);
        Assert.False(_service.IsSupported);
        Assert.Equal(0, _reader.ReadCount);
    }

    [Fact]
    public async Task Sync_ReadFailure_IsRethrownAndKeepsTheStoredContactsActive()
    {
        _reader.Contacts.Add(new DeviceContact("1", "Mama", []));
        await _service.SyncAsync();
        _reader.ThrowOnRead = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.SyncAsync());

        Assert.True(Assert.Single(await _db.Contacts.GetContactsAsync()).IsActive);
    }

    private async Task<SocialContact> ClassifyAsync(string deviceContactId, ContactGroup group, ContactImportance importance, DateTime? lastCalled = null)
    {
        var contact = (await _db.Contacts.GetContactsAsync()).Single(c => c.DeviceContactId == deviceContactId);
        contact.Group = group;
        contact.Importance = importance;
        contact.LastCalledAtUtc = lastCalled;
        await _db.Contacts.SaveContactAsync(contact);
        return contact;
    }
}
