using Erinnerfant.Models;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Proactive;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Renewing a card instead of adding a second one (issue #86), in the card system and in the worker.</summary>
public sealed class Issue86RenewTests : IAsyncLifetime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("UTC+1", TimeSpan.FromHours(1), "UTC+1", "UTC+1");

    private readonly TestDatabase _db = new();
    private readonly FakeCardAlertCoordinator _alerts = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 12, 13, 9, 30, 0, TimeSpan.FromHours(1)), Zone);
    private readonly CardService _cards;

    public Issue86RenewTests()
    {
        _cards = new CardService(_db.Cards, _alerts, _time, NullLogger<CardService>.Instance);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task Renew_ReplacesTheContentOfTheCardOfTheSameKeyAndAnnouncesItAgain()
    {
        var first = await _cards.RenewAsync(Card("Kleiner Gruß am Vormittag"));
        var second = await _cards.RenewAsync(Card("Kleiner Gruß am Mittag"));

        Assert.Equal(first.Id, second.Id);
        var visible = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Equal("Kleiner Gruß am Mittag", visible.Title);
        Assert.Equal(2, _alerts.Announced.Count);
    }

    [Fact]
    public async Task Publish_StillLeavesAnnouncementsToNewCards()
    {
        await _cards.PublishAsync(Card("Erster"));
        await _cards.PublishAsync(Card("Zweiter"));

        Assert.Single(_alerts.Announced);
    }

    [Fact]
    public async Task Renew_ReactivatesACompletedCard()
    {
        var card = await _cards.RenewAsync(Card("Vormittag"));
        await _cards.CompleteAsync(card.Id);

        await _cards.RenewAsync(Card("Mittag"));

        Assert.Equal(card.Id, Assert.Single(await _cards.GetVisibleCardsAsync()).Id);
    }

    [Fact]
    public async Task Renew_KeepsADismissedCardDismissedAndSilent()
    {
        var card = await _cards.RenewAsync(Card("Vormittag"));
        await _cards.DismissAsync(card.Id);

        await _cards.RenewAsync(Card("Mittag"));

        Assert.Empty(await _cards.GetVisibleCardsAsync());
        Assert.Single(_alerts.Announced);
    }

    [Fact]
    public async Task Renew_KeepsAParkedCardParkedAndSilent()
    {
        var card = await _cards.RenewAsync(Card("Vormittag"));
        await _cards.ParkAsync(card.Id);

        await _cards.RenewAsync(Card("Mittag"));

        Assert.Empty(await _cards.GetVisibleCardsAsync());
        Assert.Single(_alerts.Announced);
    }

    [Fact]
    public async Task Worker_RenewsTheCardOfARenewingCandidateAndBooksTheLedgerKey()
    {
        var producer = new RenewingProducer();
        var worker = new ProactiveWorkerService(
            [producer], _cards, _db.ProactiveDeliveries, new FakeSettingsService(), new ProactiveWorkerOptions(), _time, NullLogger<ProactiveWorkerService>.Instance);

        producer.Title = "Vormittag";
        producer.LedgerKey = "slot:morning";
        await worker.RunAsync();
        _time.Now = _time.Now.AddHours(2);
        producer.Title = "Mittag";
        producer.LedgerKey = "slot:noon";
        var second = await worker.RunAsync();

        Assert.Equal(1, second.DeliveredCount);
        var card = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Equal("Mittag", card.Title);
        var ledger = await _db.ProactiveDeliveries.GetSinceAsync(DateTime.MinValue);
        Assert.Equal(new[] { "slot:morning", "slot:noon" }, ledger.OrderBy(d => d.DeliveredAtUtc).Select(d => d.SourceKey));
        Assert.All(ledger, d => Assert.Equal(card.Id, d.CardId));
    }

    private static ProactiveCard Card(string title) => new()
    {
        SourceKey = "check-in:openlist:1:2026-12-13",
        CardType = ProactiveCardType.CheckIn,
        Title = title,
        ShortText = "Auf deiner Liste wartet noch etwas."
    };

    private sealed class RenewingProducer : IProactiveCardProducer
    {
        public string Title { get; set; } = string.Empty;

        public string LedgerKey { get; set; } = string.Empty;

        public ProactiveCardType CardType => ProactiveCardType.CheckIn;

        public ProactiveProducerPriority Priority => ProactiveProducerPriority.CheckIns;

        public Task<ProactiveProduction> ProduceAsync(ProactiveContext context, CancellationToken cancellationToken = default)
        {
            var card = Card(Title);
            return Task.FromResult(new ProactiveProduction(
                [new ProactiveCandidate(card, SubjectId: null, RenewsExisting: true, LedgerKey: LedgerKey)],
                [card.SourceKey!]));
        }
    }
}
