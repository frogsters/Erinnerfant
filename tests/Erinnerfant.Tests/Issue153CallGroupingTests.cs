using Erinnerfant.Models;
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
    [InlineData(6, CallDirection.Unknown)]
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

        Assert.Equal("Elisabeth hat angerufen, Du hast Anna angerufen und Du hast Ben angerufen, aber nicht erreicht.", summary.Text);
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
    [InlineData(CallDirection.Incoming, 5)]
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
        var service = new CallbackSuggestionService(_db.Calls, _db.People, cards, features, _time, NullLogger<CallbackSuggestionService>.Instance);

        var unanswered = Record("Elisabeth", CallDirection.Outgoing, 0, 3);
        var missed = Record("Anna", CallDirection.Missed, 0, 2, "0664222");
        await _db.Calls.TryAddAsync(unanswered);
        await _db.Calls.TryAddAsync(missed);
        await service.RefreshAsync();
        await service.RefreshAsync();

        var visible = await cards.GetVisibleCardsAsync();
        Assert.Equal(2, visible.Count);
        var redial = Assert.Single(visible, c => c.Title == "Willst du Elisabeth nochmal anrufen?");
        Assert.Contains(visible, c => c.Title == "Anna hat angerufen, magst du zurückrufen?");
        Assert.Equal(ProactiveCardAction.Call, redial.PrimaryAction);
        Assert.Equal("0664123", redial.PrimaryActionPayload);
        Assert.True(redial.SecondaryActions.HasFlag(ProactiveCardSecondaryActions.Later));
        Assert.True(redial.SecondaryActions.HasFlag(ProactiveCardSecondaryActions.Dismiss));

        await _db.Calls.TryAddAsync(Record("Elisabeth", CallDirection.Incoming, 200, 1));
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
            _time, NullLogger<CallDataPoolSource>.Instance);

        var entries = await source.GetEntriesAsync(DataPoolRange.ForDay(Today));

        Assert.Equal(["Lang", "Verpasst"], entries.Select(e => e.Title).Order());
    }

    [Fact]
    public async Task Knowledge_SkipsShortCalls()
    {
        var repository = new Erinnerfant.Data.KnowledgeRepository(_db.Provider);
        var writer = new KnowledgeWriter(repository, _time, NullLogger<KnowledgeWriter>.Instance);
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
            new NoCallbackSuggestions());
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
}
