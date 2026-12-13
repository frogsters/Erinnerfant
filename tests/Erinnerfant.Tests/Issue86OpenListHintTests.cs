using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Proactive;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// The hint to an open list (issue #86) through the real worker, producer and card system on SQLite in UTC+1: one card
/// per list and day that every later check-in renews, retired with the list, with the day and on upgrade.
/// </summary>
public sealed class Issue86OpenListHintTests : IAsyncLifetime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("UTC+1", TimeSpan.FromHours(1), "UTC+1", "UTC+1");
    private static readonly DateOnly Today = new(2026, 12, 13);

    private readonly TestDatabase _db = new();
    private readonly FakeCardAlertCoordinator _alerts = new();
    private readonly FakeEngagementService _engagement = new();
    private readonly FixedTimeProvider _time = new(Local(Today, 10, 0), Zone);
    private readonly Guid _billa = Guid.NewGuid();
    private readonly CardService _cards;
    private readonly ProactiveWorkerService _worker;

    public Issue86OpenListHintTests()
    {
        _cards = new CardService(_db.Cards, _alerts, _time, NullLogger<CardService>.Instance);
        var producer = new CheckInCardProducer(_engagement, _cards, new ProactiveEngagementOptions(), _time);
        _worker = new ProactiveWorkerService(
            [producer], _cards, _db.ProactiveDeliveries, new FakeSettingsService(), new ProactiveWorkerOptions(), _time, NullLogger<ProactiveWorkerService>.Instance);
        _engagement.Snapshot = OpenList(_billa);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task FourSlotsOfTheSameList_LeaveExactlyOneVisibleCard()
    {
        foreach (var (hour, title) in new[]
        {
            (10, AppResources.CheckInMorningTitle),
            (12, AppResources.CheckInNoonTitle),
            (15, AppResources.CheckInAfternoonTitle),
            (18, AppResources.CheckInEveningTitle)
        })
        {
            _time.Now = Local(Today, hour, 0);
            await _worker.RunAsync();

            var card = Assert.Single(await _cards.GetVisibleCardsAsync());
            Assert.Equal(title, card.Title);
        }

        var only = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Equal(ProactiveEngagementPlanner.CreateOpenListKey(_billa, Today), only.SourceKey);
        Assert.Equal(ProactiveCardAction.OpenList, only.PrimaryAction);
        Assert.Equal(_billa.ToString(), only.PrimaryActionPayload);
        Assert.Equal(4, _alerts.Announced.Count);
        Assert.All(_alerts.Announced, c => Assert.Equal(only.Id, c.Id));
    }

    [Fact]
    public async Task TheSlots_AreStillBookedInTheLedger()
    {
        foreach (var hour in new[] { 10, 12, 15, 18 })
        {
            _time.Now = Local(Today, hour, 0);
            await _worker.RunAsync();
        }

        var keys = (await _db.ProactiveDeliveries.GetSinceAsync(DateTime.MinValue)).OrderBy(d => d.DeliveredAtUtc).Select(d => d.SourceKey);
        Assert.Equal(
            new[] { CheckInSlot.Morning, CheckInSlot.Noon, CheckInSlot.Afternoon, CheckInSlot.EarlyEvening }
                .Select(slot => ProactiveEngagementPlanner.CreateCheckInKey(slot, Today)),
            keys);
    }

    [Fact]
    public async Task ARerunInTheSameSlot_CreatesNeitherACardNorADelivery()
    {
        await _worker.RunAsync();
        _time.Now = Local(Today, 10, 15);
        await _worker.RunAsync();
        _time.Now = Local(Today, 10, 45);
        await _worker.RunAsync();

        Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Single(_alerts.Announced);
        Assert.Single(await _db.ProactiveDeliveries.GetSinceAsync(DateTime.MinValue));
    }

    [Fact]
    public async Task ACompletedList_RetiresItsHintAndWithdrawsTheNotification()
    {
        await _worker.RunAsync();
        var hint = Assert.Single(await _cards.GetVisibleCardsAsync());

        _engagement.Snapshot = EngagementSnapshot.Empty;
        _time.Now = Local(Today, 10, 15);
        await _worker.RunAsync();

        Assert.Empty(await _cards.GetVisibleCardsAsync());
        Assert.Contains(hint.Id, _alerts.Withdrawn);
    }

    [Fact]
    public async Task TheNextDay_RetiresYesterdaysHintAndStartsOneForToday()
    {
        await _worker.RunAsync();
        var yesterday = Assert.Single(await _cards.GetVisibleCardsAsync());

        _time.Now = Local(Today.AddDays(1), 10, 0);
        await _worker.RunAsync();

        var today = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.NotEqual(yesterday.Id, today.Id);
        Assert.Equal(ProactiveEngagementPlanner.CreateOpenListKey(_billa, Today.AddDays(1)), today.SourceKey);
        Assert.Contains(yesterday.Id, _alerts.Withdrawn);
    }

    [Fact]
    public async Task ANewerOpenList_ReplacesTheHintOfTheOlderOne()
    {
        await _worker.RunAsync();
        var older = Assert.Single(await _cards.GetVisibleCardsAsync());

        _engagement.Snapshot = OpenList(Guid.NewGuid());
        _time.Now = Local(Today, 12, 0);
        await _worker.RunAsync();

        var newer = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.NotEqual(older.Id, newer.Id);
        Assert.Contains(older.Id, _alerts.Withdrawn);
    }

    [Fact]
    public async Task OnUpgrade_TheEarlierSlotCardsOfTheListAreRetiredAndTheListHasOneCard()
    {
        var slotCards = new List<ProactiveCard>();
        foreach (var (slot, hour) in new[] { (CheckInSlot.Morning, 10), (CheckInSlot.Noon, 12) })
        {
            var key = ProactiveEngagementPlanner.CreateCheckInKey(slot, Today);
            slotCards.Add(await _cards.PublishAsync(new ProactiveCard
            {
                SourceKey = key,
                CardType = ProactiveCardType.CheckIn,
                Title = slot.ToString(),
                ShortText = "Auf deiner Liste wartet noch etwas.",
                PrimaryAction = ProactiveCardAction.Navigate,
                PrimaryActionPayload = Routes.Lists
            }));
            await _db.ProactiveDeliveries.AddAsync(new ProactiveDelivery
            {
                Id = Guid.NewGuid(),
                CardId = slotCards[^1].Id,
                CardType = ProactiveCardType.CheckIn,
                SourceKey = key,
                DeliveredAtUtc = Local(Today, hour, 0).UtcDateTime
            });
        }

        _time.Now = Local(Today, 15, 0);
        await _worker.RunAsync();

        var only = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Equal(ProactiveEngagementPlanner.CreateOpenListKey(_billa, Today), only.SourceKey);
        Assert.All(slotCards, c => Assert.Contains(c.Id, _alerts.Withdrawn));
    }

    [Fact]
    public async Task OtherCheckIns_StillKeepTheirSlotCards()
    {
        _engagement.Snapshot = new EngagementSnapshot(GamesAvailable: true, HasOpenGame: true, OpenListTitle: null);
        await _worker.RunAsync();
        var game = Assert.Single(await _cards.GetVisibleCardsAsync());

        _engagement.Snapshot = OpenList(_billa);
        _time.Now = Local(Today, 12, 0);
        await _worker.RunAsync();

        var visible = await _cards.GetVisibleCardsAsync();
        Assert.Equal(2, visible.Count);
        Assert.Contains(visible, c => c.Id == game.Id);
        Assert.Equal(ProactiveEngagementPlanner.CreateCheckInKey(CheckInSlot.Morning, Today), game.SourceKey);
    }

    private static EngagementSnapshot OpenList(Guid id) =>
        new(GamesAvailable: false, HasOpenGame: false, OpenListTitle: "Billa", OpenListId: id);

    private static DateTimeOffset Local(DateOnly day, int hour, int minute) =>
        new(day.ToDateTime(new TimeOnly(hour, minute)), TimeSpan.FromHours(1));
}
