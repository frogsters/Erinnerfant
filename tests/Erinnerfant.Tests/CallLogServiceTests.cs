using Erinnerfant.Models;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Recall;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class CallLogServiceTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 23, 30, 0, TimeSpan.Zero);

    private readonly TestDatabase _db = new();
    private readonly FixedTimeProvider _time = new(Now, TimeZoneInfo.CreateCustomTimeZone("UTC+1", TimeSpan.FromHours(1), "UTC+1", "UTC+1"));
    private readonly FakeCallLogReader _reader = new();
    private readonly FakeCallNotificationService _notifications = new();
    private readonly FakeCallMonitorScheduler _scheduler = new();
    private readonly FeatureFlagService _features;
    private readonly CallLogService _service;

    public CallLogServiceTests()
    {
        var recall = new RecallService(_db.Database, new RecallScheduler(), _time, NullLogger<RecallService>.Instance);
        _features = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
        _service = new CallLogService(
            _reader, _notifications, _scheduler, _db.Calls, _db.Database, _db.People, recall, _features,
            new ContactCallTracker(_db.Contacts, _db.Calls, _reader, _time, NullLogger<ContactCallTracker>.Instance),
            _time, NullLogger<CallLogService>.Instance);
    }

    public Task InitializeAsync() => _features.InitializeAsync();

    public async Task DisposeAsync()
    {
        _features.Dispose();
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task Check_NewCompletedCall_RecordsItAndNotifiesOnce()
    {
        _reader.Entries.Add(Call("1", minutesAgo: 10, contact: "Anna"));

        var first = await _service.CheckForNewCallAsync();
        var second = await _service.CheckForNewCallAsync();

        Assert.Equal(CallCheckStatus.Notified, first.Status);
        Assert.Equal(CallCheckStatus.AlreadyProcessed, second.Status);
        var (call, callerName) = Assert.Single(_notifications.Shown);
        Assert.Equal("Anna", callerName);
        Assert.Equal(first.Call!.Id, call.Id);

        var stored = await _db.Calls.GetByExternalIdAsync("1");
        Assert.Equal(Now.UtcDateTime, stored?.NotifiedAtUtc);
        Assert.Equal(CallLogService.CheckedEntryCount, _reader.LastMaxCount);
    }

    [Fact]
    public async Task Check_TakesTheNewestCompletedConversation()
    {
        _reader.Entries.Add(Call("old", minutesAgo: 40));
        _reader.Entries.Add(Call("new", minutesAgo: 20));
        _reader.Entries.Add(Call("missed", minutesAgo: 5, direction: CallDirection.Missed, seconds: 0));
        _reader.Entries.Add(Call("cancelled", minutesAgo: 3, direction: CallDirection.Outgoing, seconds: 0));

        var result = await _service.CheckForNewCallAsync();

        Assert.Equal(CallCheckStatus.Notified, result.Status);
        Assert.Equal("new", result.Call?.ExternalCallId);
    }

    [Fact]
    public async Task Check_OnlyMissedOrUnconnectedCalls_FindsNothing()
    {
        _reader.Entries.Add(Call("missed", minutesAgo: 5, direction: CallDirection.Missed, seconds: 0));
        _reader.Entries.Add(Call("voicemail", minutesAgo: 6, direction: CallDirection.Unknown, seconds: 30));

        var result = await _service.CheckForNewCallAsync();

        Assert.Equal(CallCheckStatus.NoNewCall, result.Status);
        Assert.Empty(_notifications.Shown);
    }

    [Fact]
    public async Task Check_CallEndedBeforeTheWindow_IsNotAnnounced()
    {
        _reader.Entries.Add(Call("1", minutesAgo: (int)CallLogService.NotificationWindow.TotalMinutes + 10, seconds: 60));

        var result = await _service.CheckForNewCallAsync();

        Assert.Equal(CallCheckStatus.NoNewCall, result.Status);
        Assert.Null(await _db.Calls.GetByExternalIdAsync("1"));
    }

    [Fact]
    public async Task Check_FeatureOff_DoesNotReadTheCallLog()
    {
        _reader.Entries.Add(Call("1", minutesAgo: 10));
        await _features.SetFeatureEnabledAsync(FeatureNames.CallLog, false);

        var result = await _service.CheckForNewCallAsync();

        Assert.Equal(CallCheckStatus.FeatureDisabled, result.Status);
        Assert.Null(_reader.LastMaxCount);
        Assert.Empty(_notifications.Shown);
    }

    [Fact]
    public async Task Check_FamilyPackageOff_DisablesTheCheck()
    {
        _reader.Entries.Add(Call("1", minutesAgo: 10));
        await _features.SetPackageEnabledAsync(FeaturePackageNames.Family, false);

        Assert.Equal(CallCheckStatus.FeatureDisabled, (await _service.CheckForNewCallAsync()).Status);
    }

    [Fact]
    public async Task Check_UnsupportedPlatformOrMissingPermission_ExitsQuietly()
    {
        _reader.Entries.Add(Call("1", minutesAgo: 10));

        _reader.HasAccess = false;
        Assert.Equal(CallCheckStatus.NoAccess, (await _service.CheckForNewCallAsync()).Status);

        _reader.IsSupported = false;
        Assert.Equal(CallCheckStatus.Unsupported, (await _service.CheckForNewCallAsync()).Status);

        Assert.Null(_reader.LastMaxCount);
        Assert.Empty(_notifications.Shown);
    }

    [Fact]
    public async Task Check_NotificationsNotAllowed_LeavesTheCallForTheNextCheck()
    {
        _reader.Entries.Add(Call("1", minutesAgo: 10));
        _notifications.CanNotify = false;

        Assert.Equal(CallCheckStatus.NotificationsUnavailable, (await _service.CheckForNewCallAsync()).Status);
        Assert.Null(await _db.Calls.GetByExternalIdAsync("1"));

        _notifications.CanNotify = true;
        Assert.Equal(CallCheckStatus.Notified, (await _service.CheckForNewCallAsync()).Status);
    }

    [Fact]
    public async Task Check_FailingNotification_IsReportedAndNotRetried()
    {
        _reader.Entries.Add(Call("1", minutesAgo: 10));
        _notifications.ThrowOnShow = true;

        Assert.Equal(CallCheckStatus.NotificationFailed, (await _service.CheckForNewCallAsync()).Status);
        Assert.Equal(CallCheckStatus.AlreadyProcessed, (await _service.CheckForNewCallAsync()).Status);
    }

    [Fact]
    public async Task Check_MatchesTheContactNameToAPersonIgnoringCase()
    {
        var anna = await AddPersonAsync("Anna Huber");
        _reader.Entries.Add(Call("1", minutesAgo: 10, contact: "  anna huber "));

        var result = await _service.CheckForNewCallAsync();

        Assert.Equal(anna.Id, result.Call?.PersonId);
        Assert.Equal("Anna Huber", _notifications.Shown.Single().CallerName);
    }

    [Fact]
    public async Task Check_UnknownNumber_UsesTheNumberAsCallerName()
    {
        await AddPersonAsync("Anna");
        _reader.Entries.Add(Call("1", minutesAgo: 10, contact: null, number: "+43 664 555"));

        var result = await _service.CheckForNewCallAsync();

        Assert.Null(result.Call?.PersonId);
        Assert.Equal("+43 664 555", _notifications.Shown.Single().CallerName);
    }

    [Fact]
    public async Task FindPersonAsync_NoOrEmptyName_ReturnsNull()
    {
        await AddPersonAsync("Anna");

        Assert.Null(await _service.FindPersonAsync(null));
        Assert.Null(await _service.FindPersonAsync("  "));
        Assert.Null(await _service.FindPersonAsync("Ann"));
        Assert.NotNull(await _service.FindPersonAsync("ANNA"));
    }

    [Fact]
    public async Task SaveCallNote_CreatesCallLogEventLinkedToCallAndPersonAndSchedulesRecall()
    {
        var primary = await AddPersonAsync("Maria", isPrimary: true);
        var anna = await AddPersonAsync("Anna");
        _reader.Entries.Add(Call("1", minutesAgo: 10, contact: "Anna"));
        var call = (await _service.CheckForNewCallAsync()).Call!;

        var evt = await _service.SaveCallNoteAsync(call.Id, anna.Id, "  Sie kommt am Sonntag zum Essen ");

        var stored = await _db.Database.GetEventBySourceReferenceAsync(EventSource.CallLog, call.Id);
        Assert.Equal(evt.Id, stored?.Id);
        Assert.Equal(EventSource.CallLog, stored!.Source);
        Assert.Equal("Telefonat mit Anna: Sie kommt am Sonntag zum Essen", stored.Title);
        Assert.Equal(anna.Id, stored.PersonId);
        Assert.Equal(primary.Id, stored.CreatedByPersonId);
        Assert.Contains(_notifications.Cancelled, id => id == call.Id);

        // Called 23:20 UTC, which is already the next day in the user's time zone (UTC+1).
        Assert.Equal(new DateTime(2026, 12, 12), stored.Date);
        Assert.Equal(call.TimestampUtc, stored.LoggedAtUtc);
        Assert.Contains(await _db.Database.GetDueRecallTasksAsync(new DateTime(2027, 1, 1)), t => t.EventId == evt.Id);
    }

    [Fact]
    public async Task SaveCallNote_SecondNote_ReplacesTheFirstAndKeepsOneRecall()
    {
        _reader.Entries.Add(Call("1", minutesAgo: 10, contact: "Franz"));
        var call = (await _service.CheckForNewCallAsync()).Call!;
        var franz = await AddPersonAsync("Franz");

        var first = await _service.SaveCallNoteAsync(call.Id, personId: null, "Wetter");
        var second = await _service.SaveCallNoteAsync(call.Id, franz.Id, "Arzttermin am Montag");

        Assert.Equal(first.Id, second.Id);
        var stored = await _db.Database.GetEventAsync(first.Id);
        Assert.Equal("Telefonat mit Franz: Arzttermin am Montag", stored?.Title);
        Assert.Equal(franz.Id, stored?.PersonId);
        Assert.Equal(franz.Id, (await _db.Calls.GetAsync(call.Id))?.PersonId);
        Assert.Single(await _db.Database.GetDueRecallTasksAsync(new DateTime(2027, 1, 1)));
    }

    [Fact]
    public async Task SaveCallNote_UnknownCallOrPersonOrEmptyNote_Throws()
    {
        _reader.Entries.Add(Call("1", minutesAgo: 10));
        var call = (await _service.CheckForNewCallAsync()).Call!;

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.SaveCallNoteAsync(Guid.NewGuid(), null, "Notiz"));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.SaveCallNoteAsync(call.Id, Guid.NewGuid(), "Notiz"));
        await Assert.ThrowsAsync<ArgumentException>(() => _service.SaveCallNoteAsync(call.Id, null, "  "));
        Assert.Null(await _db.Database.GetEventBySourceReferenceAsync(EventSource.CallLog, call.Id));
    }

    [Fact]
    public async Task SaveManualCallNote_RecordsTheCallAndSavesALinkedCallLogEvent()
    {
        _reader.IsSupported = false;
        var anna = await AddPersonAsync("Anna");

        var evt = await _service.SaveManualCallNoteAsync(new ManualCallNote(anna.Id, null, CallDirection.Outgoing, "Geburtstag gratuliert"));

        Assert.Equal(EventSource.CallLog, evt.Source);
        Assert.Equal(anna.Id, evt.PersonId);
        Assert.Equal("Telefonat mit Anna: Geburtstag gratuliert", evt.Title);
        var call = await _db.Calls.GetAsync(evt.SourceReferenceId!.Value);
        Assert.NotNull(call);
        Assert.True(call!.IsManual);
        Assert.Equal(CallDirection.Outgoing, call.Direction);
        Assert.Equal(anna.Id, call.PersonId);
        Assert.Equal(Now.UtcDateTime, call.TimestampUtc);
        Assert.Null(call.NotifiedAtUtc);
        Assert.Single(await _db.Database.GetDueRecallTasksAsync(new DateTime(2027, 1, 1)));
    }

    [Fact]
    public async Task SaveManualCallNote_WithoutPerson_UsesTheTypedName()
    {
        var evt = await _service.SaveManualCallNoteAsync(new ManualCallNote(null, " Arztpraxis ", CallDirection.Incoming, "Befund ist da"));

        Assert.Null(evt.PersonId);
        Assert.Equal("Telefonat mit Arztpraxis: Befund ist da", evt.Title);
    }

    [Fact]
    public async Task GetRecentCalls_ListsConversationsWithPersonAndNoteState()
    {
        var anna = await AddPersonAsync("Anna");
        _reader.Entries.Add(Call("1", minutesAgo: 300, contact: "Anna"));
        _reader.Entries.Add(Call("2", minutesAgo: 60, contact: "Bäckerei"));
        _reader.Entries.Add(Call("3", minutesAgo: 30, direction: CallDirection.Missed, seconds: 0));
        var tracked = await _service.TrackCallAsync(_reader.Entries[0]);
        await _service.SaveCallNoteAsync(tracked.Id, anna.Id, "Einkauf besprochen");

        var recent = await _service.GetRecentCallsAsync();

        Assert.Equal(new[] { "2", "1" }, recent.Select(c => c.Entry.ExternalCallId));
        Assert.Null(recent[0].Person);
        Assert.False(recent[0].HasNote);
        Assert.Equal(anna.Id, recent[1].Person?.Id);
        Assert.True(recent[1].HasNote);
        Assert.Equal(CallLogService.RecentEntryCount, _reader.LastMaxCount);
    }

    [Fact]
    public async Task GetRecentCalls_WithoutAccess_IsEmpty()
    {
        _reader.Entries.Add(Call("1", minutesAgo: 30));
        _reader.HasAccess = false;

        Assert.Empty(await _service.GetRecentCallsAsync());
        Assert.False(_service.HasCallLogAccess);
    }

    [Fact]
    public async Task TrackCall_ReturnsTheExistingRecordOfANotifiedCall()
    {
        _reader.Entries.Add(Call("1", minutesAgo: 10));
        var notified = (await _service.CheckForNewCallAsync()).Call!;

        var tracked = await _service.TrackCallAsync(_reader.Entries[0]);

        Assert.Equal(notified.Id, tracked.Id);
    }

    [Fact]
    public async Task GetCallNoteDraft_ReturnsCallPersonAndExistingNote()
    {
        var anna = await AddPersonAsync("Anna");
        _reader.Entries.Add(Call("1", minutesAgo: 10, contact: "Anna"));
        var call = (await _service.CheckForNewCallAsync()).Call!;

        var before = await _service.GetCallNoteDraftAsync(call.Id);
        await _service.SaveCallNoteAsync(call.Id, anna.Id, "Urlaub");
        var after = await _service.GetCallNoteDraftAsync(call.Id);

        Assert.Equal(anna.Id, before?.Person?.Id);
        Assert.Null(before?.ExistingNote);
        Assert.Equal("Telefonat mit Anna: Urlaub", after?.ExistingNote);
        Assert.Null(await _service.GetCallNoteDraftAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task SyncMonitoring_FollowsFeatureAndAccess()
    {
        await _service.SyncMonitoringAsync();
        Assert.True(_scheduler.IsScheduled);

        await _features.SetFeatureEnabledAsync(FeatureNames.CallLog, false);
        await _service.SyncMonitoringAsync();
        Assert.False(_scheduler.IsScheduled);

        await _features.SetFeatureEnabledAsync(FeatureNames.CallLog, true);
        _reader.HasAccess = false;
        await _service.SyncMonitoringAsync();
        Assert.False(_scheduler.IsScheduled);
    }

    [Fact]
    public async Task Check_UpdatesTheLastCallOfMatchingContacts()
    {
        var mama = await AddContactAsync("Mama", "0664 1234567");
        _reader.Entries.Add(Call("1", minutesAgo: 10));
        _reader.Entries.Add(Call("2", minutesAgo: 5, direction: CallDirection.Missed, seconds: 0));

        await _service.CheckForNewCallAsync();

        Assert.Equal(Call("1", minutesAgo: 10).TimestampUtc, (await _db.Contacts.GetContactAsync(mama.Id))?.LastCalledAtUtc);
    }

    [Fact]
    public async Task Check_WithFeatureDisabled_LeavesTheContactsUntouched()
    {
        var mama = await AddContactAsync("Mama", "0664 1234567");
        await _features.SetFeatureEnabledAsync(FeatureNames.CallLog, false);
        _reader.Entries.Add(Call("1", minutesAgo: 10));

        await _service.CheckForNewCallAsync();

        Assert.Null((await _db.Contacts.GetContactAsync(mama.Id))?.LastCalledAtUtc);
    }

    [Fact]
    public async Task GetRecentCalls_NeverMovesTheLastCallBackwards()
    {
        var mama = await AddContactAsync("Mama", "0664 1234567");
        var latest = Now.UtcDateTime.AddMinutes(-1);
        await _db.Contacts.UpdateLastCalledAsync(mama.Id, latest);
        _reader.Entries.Add(Call("1", minutesAgo: 600));

        await _service.GetRecentCallsAsync();

        Assert.Equal(latest, (await _db.Contacts.GetContactAsync(mama.Id))?.LastCalledAtUtc);
    }

    [Fact]
    public async Task SaveManualCallNote_UpdatesTheLastCallOfTheContactWithThePersonsName()
    {
        var mama = await AddContactAsync("Mama", "0664 1234567");
        var person = await AddPersonAsync("Mama");

        await _service.SaveManualCallNoteAsync(new ManualCallNote(person.Id, null, CallDirection.Outgoing, "Rezept besprochen"));

        Assert.Equal(Now.UtcDateTime, (await _db.Contacts.GetContactAsync(mama.Id))?.LastCalledAtUtc);
    }

    private async Task<SocialContact> AddContactAsync(string name, string number)
    {
        var contact = new SocialContact { Id = Guid.NewGuid(), DeviceContactId = name, DisplayName = name, CreatedAtUtc = Now.UtcDateTime, UpdatedAtUtc = Now.UtcDateTime };
        var phone = new ContactPhoneNumber { Id = Guid.NewGuid(), ContactId = contact.Id, Number = number, MatchKey = PhoneNumberMatcher.GetMatchKey(number)! };
        await _db.Contacts.ApplySyncAsync([new SocialContactDetails(contact, [phone])], []);
        return contact;
    }

    private CallLogEntry Call(
        string id,
        int minutesAgo,
        string? contact = "Anna",
        string? number = "+43 664 1234567",
        CallDirection direction = CallDirection.Incoming,
        int seconds = 120) => new()
        {
            ExternalCallId = id,
            ContactName = contact,
            PhoneNumber = number,
            Direction = direction,
            DurationSeconds = seconds,
            TimestampUtc = Now.UtcDateTime.AddMinutes(-minutesAgo).AddSeconds(-seconds)
        };

    private async Task<Person> AddPersonAsync(string name, bool isPrimary = false)
    {
        var person = new Person { Id = Guid.NewGuid(), Name = name, IsPrimaryUser = isPrimary };
        await _db.People.SavePersonAsync(person);
        return person;
    }
}
