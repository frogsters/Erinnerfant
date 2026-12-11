using Erinnerfant.Models;
using Erinnerfant.Services.Cards;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class CardServiceTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 12, 11, 14, 0, 0, TimeSpan.Zero);

    private readonly TestDatabase _db = new();
    private readonly ManualTimeProvider _time = new(Start);
    private readonly FakeCardAlertCoordinator _alerts = new();
    private readonly CardService _service;
    private int _changes;

    public CardServiceTests()
    {
        _service = new CardService(_db.Cards, _alerts, _time, NullLogger<CardService>.Instance);
        _service.CardsChanged += (_, _) => _changes++;
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task Publish_StoresANewActiveCardAndAnnouncesIt()
    {
        var card = await _service.PublishAsync(Card("Anna", "Ruf doch Anna an."));

        Assert.NotEqual(Guid.Empty, card.Id);
        Assert.Equal(ProactiveCardStatus.Active, card.Status);
        Assert.Equal(Start.UtcDateTime, card.CreatedAtUtc);
        Assert.Equal(card.Id, Assert.Single(_alerts.Announced).Id);
        Assert.Equal(1, _changes);
        Assert.Equal("Anna", Assert.Single(await _service.GetVisibleCardsAsync()).Title);
    }

    [Fact]
    public async Task Publish_PreTruncatesTheShortText()
    {
        var text = string.Join(' ', Enumerable.Repeat("Erinnerung", 20));

        var card = await _service.PublishAsync(Card("Anna", text));

        Assert.True(card.ShortText.Length <= CardText.DefaultMaxLength);
        Assert.EndsWith(CardText.Ellipsis, card.ShortText);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Publish_RequiresATitle(string title)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.PublishAsync(Card(title, "Text")));
    }

    [Fact]
    public async Task Publish_WithAKnownSourceKey_UpdatesTheCardWithoutAnnouncingItAgain()
    {
        var first = await _service.PublishAsync(Card("Anna", "Ruf doch Anna an.", "contact:anna"));
        _time.Advance(TimeSpan.FromMinutes(30));

        var second = await _service.PublishAsync(Card("Anna Huber", "Ruf doch Anna wieder an.", "contact:anna"));

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(Start.UtcDateTime, second.CreatedAtUtc);
        Assert.Equal(Start.UtcDateTime.AddMinutes(30), second.UpdatedAtUtc);
        Assert.Equal("Anna Huber", Assert.Single(await _service.GetVisibleCardsAsync()).Title);
        Assert.Single(_alerts.Announced);
    }

    [Fact]
    public async Task Publish_NeverResurrectsADismissedCard()
    {
        var card = await _service.PublishAsync(Card("Anna", "Ruf doch Anna an.", "contact:anna"));
        await _service.DismissAsync(card.Id);

        await _service.PublishAsync(Card("Anna", "Ruf doch Anna an.", "contact:anna"));

        Assert.Empty(await _service.GetVisibleCardsAsync());
        Assert.Equal(ProactiveCardStatus.Dismissed, (await _db.Cards.GetAsync(card.Id))?.Status);
    }

    [Fact]
    public async Task GetVisibleCards_AreSortedChronologically()
    {
        await _service.PublishAsync(Card("Erste", "Text"));
        _time.Advance(TimeSpan.FromMinutes(1));
        await _service.PublishAsync(Card("Zweite", "Text"));
        _time.Advance(TimeSpan.FromMinutes(1));
        await _service.PublishAsync(Card("Dritte", "Text"));

        Assert.Equal(new[] { "Erste", "Zweite", "Dritte" }, (await _service.GetVisibleCardsAsync()).Select(c => c.Title));
    }

    [Fact]
    public async Task Dismiss_HidesTheCardAndWithdrawsItsNotification()
    {
        var card = await _service.PublishAsync(Card("Anna", "Text"));

        await _service.DismissAsync(card.Id);

        Assert.Empty(await _service.GetVisibleCardsAsync());
        Assert.Contains(card.Id, _alerts.Withdrawn);
        Assert.Equal(2, _changes);
    }

    [Fact]
    public async Task Park_HidesTheCardForAFewHoursByDefault()
    {
        var card = await _service.PublishAsync(Card("Quiz", "2 von 5 erledigt"));

        await _service.ParkAsync(card.Id);

        Assert.Empty(await _service.GetVisibleCardsAsync());
        _time.Advance(CardService.DefaultParkDuration - TimeSpan.FromMinutes(1));
        Assert.Empty(await _service.GetVisibleCardsAsync());
        _time.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(card.Id, Assert.Single(await _service.GetVisibleCardsAsync()).Id);
        Assert.InRange(CardService.DefaultParkDuration, TimeSpan.FromHours(2), TimeSpan.FromHours(4));
    }

    [Fact]
    public async Task Park_WithACustomDuration_UsesIt()
    {
        var card = await _service.PublishAsync(Card("Quiz", "Text"));

        await _service.ParkAsync(card.Id, TimeSpan.FromMinutes(15));
        _time.Advance(TimeSpan.FromMinutes(15));

        Assert.Single(await _service.GetVisibleCardsAsync());
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _service.ParkAsync(card.Id, TimeSpan.Zero));
    }

    [Fact]
    public async Task Complete_HidesTheCard()
    {
        var card = await _service.PublishAsync(Card("Anna", "Text"));

        await _service.CompleteAsync(card.Id);

        Assert.Empty(await _service.GetVisibleCardsAsync());
        Assert.Equal(ProactiveCardStatus.Completed, (await _db.Cards.GetAsync(card.Id))?.Status);
    }

    [Fact]
    public async Task StatusChangesOfUnknownCards_AreIgnored()
    {
        await _service.DismissAsync(Guid.NewGuid());
        await _service.ParkAsync(Guid.NewGuid());
        await _service.CompleteAsync(Guid.NewGuid());

        Assert.Equal(0, _changes);
    }

    [Fact]
    public async Task Retire_CompletesOpenCardsOfTheTypeThatAreNoLongerCurrent()
    {
        var anna = await _service.PublishAsync(Card("Anna", "Text", "contact:anna"));
        var ben = await _service.PublishAsync(Card("Ben", "Text", "contact:ben"));
        _time.Advance(TimeSpan.FromMinutes(1));
        var appointment = Card("Arzt", "Text", "appointment:1");
        appointment.CardType = ProactiveCardType.Appointment;
        await _service.PublishAsync(appointment);

        var retired = await _service.RetireAsync(ProactiveCardType.ContactReminder, ["contact:ben"]);

        Assert.Equal(1, retired);
        Assert.Equal(new[] { "Ben", "Arzt" }, (await _service.GetVisibleCardsAsync()).Select(c => c.Title));
        Assert.Contains(anna.Id, _alerts.Withdrawn);
        Assert.DoesNotContain(ben.Id, _alerts.Withdrawn);
        Assert.Equal(0, await _service.RetireAsync(ProactiveCardType.ContactReminder, ["contact:ben"]));
    }

    private static ProactiveCard Card(string title, string text, string? sourceKey = null) => new()
    {
        SourceKey = sourceKey,
        CardType = ProactiveCardType.ContactReminder,
        Title = title,
        ShortText = text,
        SecondaryActions = ProactiveCardSecondaryActions.Dismiss
    };
}
