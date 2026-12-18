using Erinnerfant.Models;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Models.Knowledge;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Diary;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Knowledge;
using Microsoft.Extensions.Logging.Abstractions;
using static Erinnerfant.Tests.DiaryEntries;

namespace Erinnerfant.Tests;

public sealed class Issue153CallGroupingTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 18);

    private readonly TestDatabase _db = new();
    private readonly FixedTimeProvider _time = new(Now, TimeZoneInfo.Utc);

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _db.DisposeAsync();

    private static CallRecord Record(string name, CallDirection direction, int seconds, double hoursAgo, string number = "0664123") => new()
    {
        Id = Guid.NewGuid(),
        ExternalCallId = Guid.NewGuid().ToString("N"),
        ContactName = name,
        PhoneNumber = number,
        Direction = direction,
        DurationSeconds = seconds,
        TimestampUtc = Now.UtcDateTime.AddHours(-hoursAgo)
    };

    // Outcome model

    [Theory]
    [InlineData(CallDirection.Incoming, 60, CallOutcome.IncomingAnswered)]
    [InlineData(CallDirection.Incoming, 0, CallOutcome.Missed)]
    [InlineData(CallDirection.Outgoing, 60, CallOutcome.OutgoingAnswered)]
    [InlineData(CallDirection.Outgoing, 0, CallOutcome.OutgoingUnanswered)]
    [InlineData(CallDirection.Missed, 0, CallOutcome.Missed)]
    [InlineData(CallDirection.Rejected, 0, CallOutcome.Rejected)]
    [InlineData(CallDirection.Unknown, 0, CallOutcome.Other)]
    public void Outcome_DistinguishesMissedAnsweredAndUnanswered(CallDirection direction, int seconds, CallOutcome expected) =>
        Assert.Equal(expected, CallRules.GetOutcome(direction, seconds));

    [Theory]
    [InlineData(1, CallDirection.Incoming)]
    [InlineData(7, CallDirection.Incoming)]
    [InlineData(2, CallDirection.Outgoing)]
    [InlineData(3, CallDirection.Missed)]
    [InlineData(5, CallDirection.Rejected)]
    [InlineData(4, CallDirection.Unknown)]
    [InlineData(6, CallDirection.Blocked)]
    public void AndroidCallTypes_KeepRejectedApartFromMissed(int type, CallDirection expected) =>
        Assert.Equal(expected, AndroidCallLogTypes.ToDirection(type));

    // Today summary

    [Fact]
    public void Today_NamesEachPersonOnce_WithoutATime()
    {
        var entries = new[]
        {
            Create(DataPoolSourceKind.Call, Today, "Elisabeth", 9, direction: CallDirection.Incoming),
            Create(DataPoolSourceKind.Call, Today, "Elisabeth", 11, direction: CallDirection.Missed),
            Create(DataPoolSourceKind.Call, Today, "Elisabeth", 13, direction: CallDirection.Incoming)
        };

        var summary = new DiarySummaryBuilder().Build(Today, Today, entries);

        Assert.Equal("Elisabeth hat 3× angerufen.", summary.Text);
        Assert.DoesNotContain("Uhr", summary.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Today_TwoCallsOfOnePerson_AreCountedAsOnePerson()
    {
        var entries = new[]
        {
            Create(DataPoolSourceKind.Call, Today, "Elisabeth", 9, direction: CallDirection.Incoming),
            Create(DataPoolSourceKind.Call, Today, "Elisabeth", 11, direction: CallDirection.Incoming),
            Create(DataPoolSourceKind.Appointment, Today, "Arzt", 10)
        };

        var summary = new DiarySummaryBuilder().Build(Today, Today, entries);

        Assert.Equal("Termin „Arzt“ um 10:00 Uhr und Elisabeth hat 2× angerufen.", summary.Text);
    }

    [Fact]
    public void Today_DifferentPeople_GetTheirOwnPhrase()
    {
        var entries = new[]
        {
            Create(DataPoolSourceKind.Call, Today, "Elisabeth", 9, direction: CallDirection.Incoming),
            Create(DataPoolSourceKind.Call, Today, "Anna", 11, direction: CallDirection.Outgoing) with { Duration = TimeSpan.FromMinutes(5) },
            Create(DataPoolSourceKind.Call, Today, "Ben", 12, direction: CallDirection.Outgoing) with { Duration = TimeSpan.Zero }
        };

        var summary = new DiarySummaryBuilder().Build(Today, Today, entries);

        Assert.Equal("Elisabeth hat angerufen, du hast Anna angerufen und du hast Ben angerufen, aber nicht erreicht.", summary.Text);
    }

    [Fact]
    public void Today_PersonWhoCalledAndWasCalled_IsNamedAsCaller()
    {
        var entries = new[]
        {
            Create(DataPoolSourceKind.Call, Today, "Elisabeth", 9, direction: CallDirection.Outgoing) with { Duration = TimeSpan.FromMinutes(2) },
            Create(DataPoolSourceKind.Call, Today, "elisabeth", 11, direction: CallDirection.Incoming)
        };

        Assert.Equal("Elisabeth hat angerufen.", new DiarySummaryBuilder().Build(Today, Today, entries).Text);
    }

    // Callback suggestions

    [Fact]
    public void Redial_IsSuggestedAfterAnUnansweredOutgoingCall()
    {
        var suggestion = Assert.Single(CallbackPlanner.Plan([Record("Elisabeth", CallDirection.Outgoing, 0, 2)], Now.UtcDateTime));

        Assert.Equal(CallbackReason.OutgoingUnanswered, suggestion.Reason);
    }

    [Fact]
    public void Callback_IsSuggestedAfterAMissedIncomingCall()
    {
        var suggestion = Assert.Single(CallbackPlanner.Plan([Record("Elisabeth", CallDirection.Missed, 0, 2)], Now.UtcDateTime));

        Assert.Equal(CallbackReason.Missed, suggestion.Reason);
    }

    [Theory]
    [InlineData(CallDirection.Incoming, 120)]
    [InlineData(CallDirection.Outgoing, 120)]
    [InlineData(CallDirection.Incoming, 60)]
    public void Suggestion_IsWithdrawnOnceAConversationFollowed(CallDirection laterDirection, int seconds) =>
        Assert.Empty(CallbackPlanner.Plan(
            [Record("Elisabeth", CallDirection.Outgoing, 0, 3), Record("Elisabeth", laterDirection, seconds, 1)],
            Now.UtcDateTime));

    [Fact]
    public void Suggestion_StaysWhenTheConversationWasBeforeTheMissedCall() =>
        Assert.Single(CallbackPlanner.Plan(
            [Record("Elisabeth", CallDirection.Incoming, 120, 4), Record("Elisabeth", CallDirection.Missed, 0, 2)],
            Now.UtcDateTime));

    [Fact]
    public void Suggestion_IgnoresRejectedCallsAndOldCalls()
    {
        Assert.Empty(CallbackPlanner.Plan([Record("Elisabeth", CallDirection.Rejected, 0, 2)], Now.UtcDateTime));
        Assert.Empty(CallbackPlanner.Plan([Record("Elisabeth", CallDirection.Missed, 0, 30)], Now.UtcDateTime));
    }

    [Fact]
    public void Suggestion_LooksAtEachPersonSeparately()
    {
        var suggestions = CallbackPlanner.Plan(
            [
                Record("Elisabeth", CallDirection.Outgoing, 0, 3, "0664111"),
                Record("Anna", CallDirection.Missed, 0, 2, "0664222"),
                Record("Anna", CallDirection.Incoming, 90, 1, "0664222")
            ],
            Now.UtcDateTime);

        Assert.Equal("Elisabeth", Assert.Single(suggestions).Trigger.ContactName);
    }

    [Fact]
    public async Task Cards_ArePublishedWithTheAgreedTexts_AndCompletedAfterAConversation()
    {
        var features = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
        await features.InitializeAsync();
        var cards = new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), _time, NullLogger<CardService>.Instance);
        var service = new CallbackSuggestionService(_db.Calls, _db.People, cards, features, _time, NullLogger<CallbackSuggestionService>.Instance, new FakeSettingsService(), _db.Contacts);

        var unanswered = Record("Elisabeth", CallDirection.Outgoing, 0, 3, "06641234567");
        var missed = Record("Anna", CallDirection.Missed, 0, 2, "06642234567");
        await _db.Calls.TryAddAsync(unanswered);
        await _db.Calls.TryAddAsync(missed);
        await AddContactsAsync("06641234567", "06642234567");
        await service.RefreshAsync();
        await service.RefreshAsync();

        var visible = await cards.GetVisibleCardsAsync();
        Assert.Equal(2, visible.Count);
        var redial = Assert.Single(visible, c => c.Title == "Willst du Elisabeth nochmal anrufen?");
        Assert.Contains(visible, c => c.Title == "Anna hat angerufen, magst du zurückrufen?");
        Assert.Equal(ProactiveCardAction.Call, redial.PrimaryAction);
        Assert.Equal("06641234567", redial.PrimaryActionPayload);
        Assert.True(redial.SecondaryActions.HasFlag(ProactiveCardSecondaryActions.Later));
        Assert.True(redial.SecondaryActions.HasFlag(ProactiveCardSecondaryActions.Dismiss));

        await _db.Calls.TryAddAsync(Record("Elisabeth", CallDirection.Incoming, 200, 1, "06641234567"));
        await service.RefreshAsync();

        var remaining = Assert.Single(await cards.GetVisibleCardsAsync());
        Assert.Equal("Anna hat angerufen, magst du zurückrufen?", remaining.Title);
        features.Dispose();
    }

    // Short calls

    [Theory]
    [InlineData(CallDirection.Incoming, 14, false, true)]
    [InlineData(CallDirection.Outgoing, 14, false, true)]
    [InlineData(CallDirection.Incoming, 15, false, false)]
    [InlineData(CallDirection.Missed, 0, false, false)]
    [InlineData(CallDirection.Outgoing, 0, false, false)]
    [InlineData(CallDirection.Incoming, 0, true, false)]
    public void ShortCall_IsAnAnsweredCallUnderFifteenSeconds(CallDirection direction, int seconds, bool manual, bool expected)
    {
        var call = Record("Anna", direction, seconds, 1);
        if (manual)
        {
            call.ExternalCallId = null;
        }

        Assert.Equal(15, CallRules.ShortCallThresholdSeconds);
        Assert.Equal(expected, CallRules.IsShortConversation(call));
    }

    [Fact]
    public async Task Diary_LeavesOutShortCalls_ButKeepsMissedOnes()
    {
        await _db.Calls.TryAddAsync(Record("Kurz", CallDirection.Incoming, 8, 2));
        await _db.Calls.TryAddAsync(Record("Lang", CallDirection.Outgoing, 60, 2, "0664333"));
        await _db.Calls.TryAddAsync(Record("Verpasst", CallDirection.Missed, 0, 2, "0664444"));
        var source = new CallDataPoolSource(
            _db.Calls, _db.People, _db.Contacts,
            new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance),
            _time, new FakeSettingsService(), NullLogger<CallDataPoolSource>.Instance);

        var entries = await source.GetEntriesAsync(DataPoolRange.ForDay(Today));

        Assert.Equal(["Lang", "Verpasst"], entries.Select(e => e.Title).Order());
    }

    [Fact]
    public async Task Knowledge_SkipsShortCalls()
    {
        var repository = new Erinnerfant.Data.KnowledgeRepository(_db.Provider);
        var writer = new KnowledgeWriter(repository, _time, new FakeSettingsService(), NullLogger<KnowledgeWriter>.Instance);
        await writer.WriteCallAsync(Record("Kurz", CallDirection.Incoming, 8, 2));
        await writer.WriteCallAsync(Record("Lang", CallDirection.Incoming, 60, 2));

        var stored = await repository.QueryAsync();
        Assert.Single(stored);
    }

    [Theory]
    [InlineData(5, false)]
    [InlineData(60, true)]
    public async Task CallNoteReminder_SkipsShortCalls(int seconds, bool notified)
    {
        var features = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
        await features.InitializeAsync();
        var reader = new FakeCallHistory();
        var notifications = new FakeCallNotificationService();
        var service = new CallLogService(
            reader, notifications, _db.Calls, _db.Database, _db.People, features,
            new ContactCallTracker(_db.Contacts, _db.Calls, reader, new FakeSettingsService(), _time, NullLogger<ContactCallTracker>.Instance),
            _time, NullLogger<CallLogService>.Instance,
            new MissedCallNoticeService(new FakeMissedCallNoticeStore(), new Services.Apps.UnsupportedActiveNotificationSource(), _time, NullLogger<MissedCallNoticeService>.Instance),
            new NoCallbackSuggestions(), new FakeSettingsService());
        reader.Entries.Add(new CallLogEntry
        {
            ExternalCallId = "short",
            ContactName = "Anna",
            Direction = CallDirection.Incoming,
            DurationSeconds = seconds,
            TimestampUtc = Now.UtcDateTime.AddMinutes(-10)
        });

        var result = await service.CheckForNewCallAsync();

        Assert.Equal(notified, result.Status == CallCheckStatus.Notified);
        features.Dispose();
    }

    private async Task AddContactsAsync(params string[] numbers)
    {
        var upserts = numbers.Select(n =>
        {
            var contact = new SocialContact { Id = Guid.NewGuid(), DeviceContactId = "lookup-" + n, DisplayName = "Kontakt " + n };
            var key = Erinnerfant.Services.Contacts.PhoneNumberMatcher.GetMatchKey(n)!;
            return new SocialContactDetails(contact, [new ContactPhoneNumber { Id = Guid.NewGuid(), ContactId = contact.Id, Number = n, MatchKey = key }]);
        }).ToList();
        await _db.Contacts.ApplySyncAsync(upserts, []);
    }

    [Theory]
    [InlineData(CallDirection.Incoming)]
    [InlineData(CallDirection.Outgoing)]
    public void ShortAnsweredCall_DoesNotWithdrawASuggestion(CallDirection later) =>
        Assert.Single(CallbackPlanner.Plan(
            [Record("Elisabeth", CallDirection.Missed, 0, 3), Record("Elisabeth", later, 5, 1)],
            Now.UtcDateTime));

    [Fact]
    public void HigherThreshold_TreatsLongerCallsAsShort() =>
        Assert.Single(CallbackPlanner.Plan(
            [Record("Elisabeth", CallDirection.Missed, 0, 3), Record("Elisabeth", CallDirection.Incoming, 20, 1)],
            Now.UtcDateTime,
            shortCallSeconds: 30));

    [Fact]
    public void BlockedAndSilencedCalls_SuggestNoCallback()
    {
        Assert.Empty(CallbackPlanner.Plan([Record("Spam", CallDirection.Blocked, 0, 2)], Now.UtcDateTime));
        Assert.Empty(CallbackPlanner.Plan([Silenced(Record("Spam", CallDirection.Missed, 0, 2))], Now.UtcDateTime));
        Assert.True(AndroidCallLogTypes.IsScreeningSilenced(1L << 21));
        Assert.False(AndroidCallLogTypes.IsScreeningSilenced(0));
    }

    [Fact]
    public async Task UnknownNumbers_GetNoCallbackCard_UnlessTheCaregiverAllowsThem()
    {
        var features = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
        await features.InitializeAsync();
        var settings = new FakeSettingsService();
        var cards = new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), _time, NullLogger<CardService>.Instance);
        var service = new CallbackSuggestionService(_db.Calls, _db.People, cards, features, _time, NullLogger<CallbackSuggestionService>.Instance, settings, _db.Contacts);
        await _db.Calls.TryAddAsync(Record("Unbekannt", CallDirection.Missed, 0, 2, "0664999"));

        await service.RefreshAsync();
        Assert.Empty(await cards.GetVisibleCardsAsync());

        settings.Save(settings.Current with { CallbackForUnknownNumbers = true });
        await service.RefreshAsync();
        Assert.Single(await cards.GetVisibleCardsAsync());

        settings.Save(settings.Current with { CallbackForUnknownNumbers = false });
        await service.RefreshAsync();
        Assert.Empty(await cards.GetVisibleCardsAsync());
        features.Dispose();
    }

    [Fact]
    public void NewCallSettings_HaveTheAgreedDefaults_AndAreStored()
    {
        var defaults = new AppSettings();
        Assert.Equal(15, defaults.ShortCallSeconds);
        Assert.False(defaults.CallbackForUnknownNumbers);

        var stored = AppSettingsStorage.ToStoredValues(defaults with { ShortCallSeconds = 30, CallbackForUnknownNumbers = true });
        var read = AppSettingsStorage.FromStoredValues(k => stored.GetValueOrDefault(k), NullLogger.Instance);
        Assert.Equal(30, read.ShortCallSeconds);
        Assert.True(read.CallbackForUnknownNumbers);

        var invalid = new Dictionary<string, string>(stored) { [AppSettingsStorage.ShortCallSecondsKey] = "7" };
        Assert.Equal(15, AppSettingsStorage.FromStoredValues(k => invalid.GetValueOrDefault(k), NullLogger.Instance).ShortCallSeconds);
    }

    [Theory]
    [InlineData(CallDirection.Incoming)]
    [InlineData(CallDirection.Outgoing)]
    public async Task ConfiguredThreshold_AppliesToBothDirections_InTheDiary(CallDirection direction)
    {
        await _db.Calls.TryAddAsync(Record("Kurz", direction, 20, 2));
        var settings = new FakeSettingsService();
        settings.Save(settings.Current with { ShortCallSeconds = 30 });
        var source = new CallDataPoolSource(
            _db.Calls, _db.People, _db.Contacts,
            new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance),
            _time, settings, NullLogger<CallDataPoolSource>.Instance);

        Assert.Empty(await source.GetEntriesAsync(DataPoolRange.ForDay(Today)));

        settings.Save(settings.Current with { ShortCallSeconds = 10 });
        Assert.Single(await source.GetEntriesAsync(DataPoolRange.ForDay(Today)));
    }

    private static CallRecord Silenced(CallRecord call)
    {
        call.IsScreeningSilenced = true;
        return call;
    }
}
