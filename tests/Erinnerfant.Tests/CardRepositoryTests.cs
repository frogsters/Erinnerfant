using Erinnerfant.Models;

namespace Erinnerfant.Tests;

public sealed class CardRepositoryTests : IAsyncLifetime
{
    private static readonly DateTime Now = new(2026, 12, 11, 14, 0, 0, DateTimeKind.Utc);

    private readonly TestDatabase _db = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task Save_StoresAllFieldsAndUpdatesInPlace()
    {
        var card = Card("Anna", Now.AddMinutes(-5), sourceKey: "contact:anna");
        card.Category = "Familie";
        card.AvatarPath = "content://contacts/1/photo";
        card.PrimaryAction = ProactiveCardAction.Call;
        card.PrimaryActionPayload = "+43 664 1234567";
        card.SecondaryActions = ProactiveCardSecondaryActions.Dismiss | ProactiveCardSecondaryActions.Later;
        card.Accent = ProactiveCardAccent.Alert;
        await _db.Cards.SaveAsync(card);

        card.Title = "Anna Huber";
        await _db.Cards.SaveAsync(card);
        var stored = await _db.Cards.GetAsync(card.Id);

        Assert.NotNull(stored);
        Assert.Equal("Anna Huber", stored.Title);
        Assert.Equal("Familie", stored.Category);
        Assert.Equal("content://contacts/1/photo", stored.AvatarPath);
        Assert.Equal(ProactiveCardAction.Call, stored.PrimaryAction);
        Assert.Equal("+43 664 1234567", stored.PrimaryActionPayload);
        Assert.Equal(ProactiveCardSecondaryActions.Dismiss | ProactiveCardSecondaryActions.Later, stored.SecondaryActions);
        Assert.Equal(ProactiveCardAccent.Alert, stored.Accent);
        Assert.Equal(card.Id, (await _db.Cards.GetBySourceKeyAsync("contact:anna"))?.Id);
        Assert.Single(await _db.Cards.GetVisibleAsync(Now));
    }

    [Fact]
    public async Task GetMissing_ReturnsNull()
    {
        Assert.Null(await _db.Cards.GetAsync(Guid.NewGuid()));
        Assert.Null(await _db.Cards.GetBySourceKeyAsync("unknown"));
    }

    [Fact]
    public async Task GetVisible_ReturnsActiveAndDueParkedCardsOldestFirst()
    {
        await _db.Cards.SaveAsync(Card("Später", Now.AddHours(-3), ProactiveCardStatus.Active));
        await _db.Cards.SaveAsync(Card("Früh", Now.AddHours(-5), ProactiveCardStatus.Active));
        await _db.Cards.SaveAsync(Card("Wieder da", Now.AddHours(-4), ProactiveCardStatus.Parked, parkedUntil: Now.AddMinutes(-1)));
        await _db.Cards.SaveAsync(Card("Geparkt", Now.AddHours(-6), ProactiveCardStatus.Parked, parkedUntil: Now.AddHours(2)));
        await _db.Cards.SaveAsync(Card("Weg", Now.AddHours(-7), ProactiveCardStatus.Dismissed));
        await _db.Cards.SaveAsync(Card("Erledigt", Now.AddHours(-8), ProactiveCardStatus.Completed));

        var visible = await _db.Cards.GetVisibleAsync(Now);

        Assert.Equal(new[] { "Früh", "Wieder da", "Später" }, visible.Select(c => c.Title));
    }

    [Fact]
    public async Task GetOpenByType_ReturnsActiveAndParkedCardsOfThatTypeOnly()
    {
        await _db.Cards.SaveAsync(Card("Anna", Now, ProactiveCardStatus.Active));
        await _db.Cards.SaveAsync(Card("Ben", Now, ProactiveCardStatus.Parked, parkedUntil: Now.AddHours(1)));
        await _db.Cards.SaveAsync(Card("Carla", Now, ProactiveCardStatus.Dismissed));
        var appointment = Card("Arzt", Now, ProactiveCardStatus.Active);
        appointment.CardType = ProactiveCardType.Appointment;
        await _db.Cards.SaveAsync(appointment);

        var open = await _db.Cards.GetOpenByTypeAsync(ProactiveCardType.ContactReminder);

        Assert.Equal(new[] { "Anna", "Ben" }, open.Select(c => c.Title).Order());
    }

    [Theory]
    [InlineData(ProactiveCardStatus.Active, null, true)]
    [InlineData(ProactiveCardStatus.Parked, null, true)]
    [InlineData(ProactiveCardStatus.Parked, -1, true)]
    [InlineData(ProactiveCardStatus.Parked, 0, true)]
    [InlineData(ProactiveCardStatus.Parked, 1, false)]
    [InlineData(ProactiveCardStatus.Dismissed, null, false)]
    [InlineData(ProactiveCardStatus.Completed, null, false)]
    public void IsVisibleAt_FollowsTheStatusAndTheParkingTime(ProactiveCardStatus status, int? parkedMinutes, bool expected)
    {
        var card = Card("Karte", Now, status, parkedMinutes is null ? null : Now.AddMinutes(parkedMinutes.Value));

        Assert.Equal(expected, card.IsVisibleAt(Now));
    }

    private static ProactiveCard Card(
        string title,
        DateTime createdAtUtc,
        ProactiveCardStatus status = ProactiveCardStatus.Active,
        DateTime? parkedUntil = null,
        string? sourceKey = null) => new()
        {
            Id = Guid.NewGuid(),
            SourceKey = sourceKey,
            CardType = ProactiveCardType.ContactReminder,
            Title = title,
            ShortText = $"Ruf doch {title} an.",
            CreatedAtUtc = createdAtUtc,
            UpdatedAtUtc = createdAtUtc,
            Status = status,
            ParkedUntilUtc = parkedUntil
        };
}
