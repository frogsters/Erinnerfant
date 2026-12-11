using Erinnerfant.Models;
using Erinnerfant.Services.Contacts;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class ContactCallTrackerTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    private readonly TestDatabase _db = new();
    private readonly FakeCallLogReader _callLog = new();
    private readonly FixedTimeProvider _time = new(Now);
    private readonly FakeSettingsService _settings = new();
    private readonly ContactCallTracker _tracker;

    public ContactCallTrackerTests()
    {
        _tracker = new ContactCallTracker(_db.Contacts, _db.Calls, _callLog, _settings, _time, NullLogger<ContactCallTracker>.Instance);
    }

    private static DateTime DaysAgo(int days) => Now.UtcDateTime.AddDays(-days);

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task RecordCalls_MatchesNumbersInAnyNotationAndKeepsTheLatestCall()
    {
        var mama = await AddContactAsync("Mama", "+43 664 1234567", secondNumber: "01 5123456");
        var papa = await AddContactAsync("Papa", "0676 7654321");

        var updated = await _tracker.RecordCallsAsync(
        [
            new ContactCall("0664/123 45 67", null, DaysAgo(9)),
            new ContactCall("+4315123456", null, DaysAgo(3)),
            new ContactCall("0043 664 1234567", null, DaysAgo(6))
        ]);

        Assert.Equal(1, updated);
        Assert.Equal(DaysAgo(3), await LastCalledAsync(mama));
        Assert.Null(await LastCalledAsync(papa));
    }

    [Fact]
    public async Task RecordCalls_OlderCall_NeverMovesTheLastCallBackwards()
    {
        var mama = await AddContactAsync("Mama", "0664 1234567");
        await _tracker.RecordCallsAsync([new ContactCall("0664 1234567", null, DaysAgo(1))]);

        var updated = await _tracker.RecordCallsAsync([new ContactCall("0664 1234567", null, DaysAgo(10))]);

        Assert.Equal(0, updated);
        Assert.Equal(DaysAgo(1), await LastCalledAsync(mama));
    }

    [Fact]
    public async Task RecordCalls_SameNumberOnTwoContacts_UpdatesBoth()
    {
        var mama = await AddContactAsync("Mama", "01 5123456");
        var papa = await AddContactAsync("Papa", "+43 1 5123456");

        Assert.Equal(2, await _tracker.RecordCallsAsync([new ContactCall("015123456", null, DaysAgo(2))]));

        Assert.Equal(DaysAgo(2), await LastCalledAsync(mama));
        Assert.Equal(DaysAgo(2), await LastCalledAsync(papa));
    }

    [Fact]
    public async Task RecordCalls_WithoutUsableNumber_MatchesAUniqueName()
    {
        var mama = await AddContactAsync("Mama", "0664 1234567");
        var anna1 = await AddContactAsync("Anna", "0699 1111111", deviceId: "anna-1");
        var anna2 = await AddContactAsync("Anna", "0699 2222222", deviceId: "anna-2");

        await _tracker.RecordCallsAsync(
        [
            new ContactCall(null, " mama ", DaysAgo(2)),
            new ContactCall("112", "Anna", DaysAgo(1)),
            new ContactCall(null, null, DaysAgo(1))
        ]);

        Assert.Equal(DaysAgo(2), await LastCalledAsync(mama));
        Assert.Null(await LastCalledAsync(anna1));
        Assert.Null(await LastCalledAsync(anna2));
    }

    [Fact]
    public async Task RecordCalls_WithANumber_DoesNotFallBackToTheName()
    {
        var mama = await AddContactAsync("Mama", "0664 1234567");

        await _tracker.RecordCallsAsync([new ContactCall("0676 9999999", "Mama", DaysAgo(1))]);

        Assert.Null(await LastCalledAsync(mama));
    }

    [Fact]
    public async Task RecordCalls_InactiveContact_IsStillUpdated()
    {
        var mama = await AddContactAsync("Mama", "0664 1234567", active: false);

        await _tracker.RecordCallsAsync([new ContactCall("0664 1234567", null, DaysAgo(1))]);

        Assert.Equal(DaysAgo(1), await LastCalledAsync(mama));
    }

    [Fact]
    public async Task RecordCalls_NothingToMatch_ReturnsZero()
    {
        Assert.Equal(0, await _tracker.RecordCallsAsync([]));
        Assert.Equal(0, await _tracker.RecordCallsAsync([new ContactCall("0664 1234567", "Mama", DaysAgo(1))]));
    }

    [Fact]
    public async Task Refresh_UsesRecentStoredCallsAndConversationsInTheCallLog()
    {
        var mama = await AddContactAsync("Mama", "0664 1234567");
        var papa = await AddContactAsync("Papa", "0676 7654321");
        var anna = await AddContactAsync("Anna", "0699 1111111");
        await _db.Calls.SaveAsync(new CallRecord { Id = Guid.NewGuid(), PhoneNumber = "0664 1234567", TimestampUtc = DaysAgo(30) });
        await _db.Calls.SaveAsync(new CallRecord { Id = Guid.NewGuid(), PhoneNumber = "0699 1111111", TimestampUtc = DaysAgo(400) });
        _callLog.Entries.Add(new CallLogEntry { ExternalCallId = "1", PhoneNumber = "0676 7654321", DurationSeconds = 75, Direction = CallDirection.Outgoing, TimestampUtc = DaysAgo(4) });
        _callLog.Entries.Add(new CallLogEntry { ExternalCallId = "2", PhoneNumber = "0664 1234567", Direction = CallDirection.Missed, TimestampUtc = DaysAgo(1) });

        Assert.Equal(2, await _tracker.RefreshAsync());

        Assert.Equal(DaysAgo(30), await LastCalledAsync(mama));
        Assert.Equal(DaysAgo(4), await LastCalledAsync(papa));
        Assert.Null(await LastCalledAsync(anna));
        Assert.Equal(ContactCallTracker.RefreshEntryCount, _callLog.LastMaxCount);
    }

    [Fact]
    public async Task RecordCalls_ShorterThanSixtySeconds_DoNotCountAsContacted()
    {
        var mama = await AddContactAsync("Mama", "0664 1234567");

        Assert.Equal(0, await _tracker.RecordCallsAsync([new ContactCall("0664 1234567", null, DaysAgo(1), DurationSeconds: 59)]));
        Assert.Null(await LastCalledAsync(mama));

        Assert.Equal(1, await _tracker.RecordCallsAsync([new ContactCall("0664 1234567", null, DaysAgo(2), DurationSeconds: 60)]));
        Assert.Equal(DaysAgo(2), await LastCalledAsync(mama));
    }

    [Fact]
    public async Task RecordCalls_WithTheMinimumLoweredToThirtySeconds_CountShortCalls()
    {
        var mama = await AddContactAsync("Mama", "0664 1234567");
        _settings.Save(_settings.Current with { MinimumCallSeconds = 30 });

        Assert.Equal(0, await _tracker.RecordCallsAsync([new ContactCall("0664 1234567", null, DaysAgo(1), DurationSeconds: 29)]));
        Assert.Equal(1, await _tracker.RecordCallsAsync([new ContactCall("0664 1234567", null, DaysAgo(1), DurationSeconds: 30)]));
        Assert.Equal(DaysAgo(1), await LastCalledAsync(mama));
    }

    [Fact]
    public async Task Refresh_IgnoresCallsExcludedFromScoringButCountsManualCalls()
    {
        var mama = await AddContactAsync("Mama", "0664 1234567");
        var papa = await AddContactAsync("Papa", "0676 7654321");
        await _db.Calls.SaveAsync(new CallRecord { Id = Guid.NewGuid(), ExternalCallId = "7", PhoneNumber = "0664 1234567", DurationSeconds = 300, TimestampUtc = DaysAgo(2), IsExcludedFromScoring = true });
        await _db.Calls.SaveAsync(new CallRecord { Id = Guid.NewGuid(), PhoneNumber = "0676 7654321", TimestampUtc = DaysAgo(3) });
        _callLog.HasAccess = false;

        await _tracker.RefreshAsync();

        Assert.Null(await LastCalledAsync(mama));
        Assert.Equal(DaysAgo(3), await LastCalledAsync(papa));
    }

    [Fact]
    public async Task Refresh_WithoutCallLogAccess_UsesTheStoredCallsOnly()
    {
        var mama = await AddContactAsync("Mama", "0664 1234567");
        await _db.Calls.SaveAsync(new CallRecord { Id = Guid.NewGuid(), PhoneNumber = "0664 1234567", TimestampUtc = DaysAgo(30) });
        _callLog.HasAccess = false;

        await _tracker.RefreshAsync();

        Assert.Equal(DaysAgo(30), await LastCalledAsync(mama));
        Assert.Null(_callLog.LastMaxCount);
    }

    private async Task<SocialContact> AddContactAsync(string name, string number, string? secondNumber = null, string? deviceId = null, bool active = true)
    {
        var contact = new SocialContact
        {
            Id = Guid.NewGuid(),
            DeviceContactId = deviceId ?? name,
            DisplayName = name,
            IsActive = active,
            CreatedAtUtc = DaysAgo(100),
            UpdatedAtUtc = DaysAgo(100)
        };
        var phones = new[] { number, secondNumber }
            .OfType<string>()
            .Select(n => new ContactPhoneNumber { Id = Guid.NewGuid(), ContactId = contact.Id, Number = n, MatchKey = PhoneNumberMatcher.GetMatchKey(n)! })
            .ToList();
        await _db.Contacts.ApplySyncAsync([new SocialContactDetails(contact, phones)], []);
        return contact;
    }

    private async Task<DateTime?> LastCalledAsync(SocialContact contact) =>
        (await _db.Contacts.GetContactAsync(contact.Id))?.LastCalledAtUtc;
}
