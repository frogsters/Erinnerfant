using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging.Abstractions;
using static Erinnerfant.Tests.QuizTestData;

namespace Erinnerfant.Tests;

public sealed class QuizInvitationServiceTests : IAsyncDisposable
{
    // 10:00 in Vienna.
    private static readonly DateTimeOffset Morning = new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);
    private readonly TestDatabase _db = new();
    private readonly FixedTimeProvider _time = new(Morning, Vienna);
    private readonly FakeFeatureFlagService _features = new();
    private readonly CardService _cards;
    private readonly QuizInvitationService _service;

    public QuizInvitationServiceTests()
    {
        _cards = new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), _time, NullLogger<CardService>.Instance);
        _service = new QuizInvitationService(_cards, _db.Scores, _features, _time);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Invitation_IsASequentialCardThatCanOnlyBeParked()
    {
        await _service.RefreshAsync();

        var card = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Equal(ProactiveCardType.QuizInvitation, card.CardType);
        Assert.Equal(QuizInvitationService.CreateSourceKey(new DateOnly(2026, 12, 11)), card.SourceKey);
        Assert.Equal("0 von 5 erledigt – tippe, um zu spielen.", card.ShortText);
        Assert.Equal(ProactiveCardAction.Navigate, card.PrimaryAction);
        Assert.Equal(Routes.Games, card.PrimaryActionPayload);
        Assert.Equal(ProactiveCardSecondaryActions.Later, card.SecondaryActions);
        Assert.False(card.SecondaryActions.HasFlag(ProactiveCardSecondaryActions.Dismiss));
    }

    [Fact]
    public async Task Progress_CountsTodaysFinishedRoundsAndKeepsTheCardInPlace()
    {
        await _service.RefreshAsync();
        var first = Assert.Single(await _cards.GetVisibleCardsAsync());
        await _db.Scores.AddScoreAsync(Score(Morning.UtcDateTime.AddMinutes(5), 80, 1));
        await _db.Scores.AddScoreAsync(Score(Morning.UtcDateTime.AddMinutes(9), 80, 1));
        await _db.Scores.AddScoreAsync(Score(Morning.UtcDateTime.AddMinutes(12), 20, 2, isCompleted: false));
        await _db.Scores.AddScoreAsync(Score(Morning.UtcDateTime.AddDays(-1), 80, 1));

        await _service.RefreshAsync();

        var card = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Equal(first.Id, card.Id);
        Assert.Equal("2 von 5 erledigt – tippe, um zu spielen.", card.ShortText);
    }

    [Fact]
    public async Task ParkedCard_StaysParkedWhenTheProgressChanges()
    {
        await _service.RefreshAsync();
        var card = Assert.Single(await _cards.GetVisibleCardsAsync());
        await _cards.ParkAsync(card.Id);
        await _db.Scores.AddScoreAsync(Score(Morning.UtcDateTime.AddMinutes(5), 80, 1));

        await _service.RefreshAsync();

        Assert.Empty(await _cards.GetVisibleCardsAsync());
        Assert.Equal(ProactiveCardStatus.Parked, (await _cards.FindBySourceKeyAsync(card.SourceKey!))!.Status);
    }

    [Fact]
    public async Task FinishedSequence_CompletesTheCard()
    {
        await _service.RefreshAsync();
        for (var i = 0; i < QuizInvitationService.DailyRounds; i++)
        {
            await _db.Scores.AddScoreAsync(Score(Morning.UtcDateTime.AddMinutes(i + 1), 80, 1));
        }

        await _service.RefreshAsync();
        await _service.RefreshAsync();

        Assert.Empty(await _cards.GetVisibleCardsAsync());
        Assert.Equal(ProactiveCardStatus.Completed, (await _cards.FindBySourceKeyAsync(QuizInvitationService.CreateSourceKey(new DateOnly(2026, 12, 11))))!.Status);
    }

    [Fact]
    public async Task EarlyMorning_HasNoInvitationYet()
    {
        _time.Now = new DateTimeOffset(2026, 12, 11, 6, 30, 0, TimeSpan.Zero);

        await _service.RefreshAsync();

        Assert.Empty(await _cards.GetVisibleCardsAsync());
    }

    [Fact]
    public async Task NextDay_RetiresYesterdaysCard()
    {
        await _service.RefreshAsync();
        _time.Now = Morning.AddDays(1);

        await _service.RefreshAsync();

        var card = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Equal(QuizInvitationService.CreateSourceKey(new DateOnly(2026, 12, 12)), card.SourceKey);
    }

    [Fact]
    public async Task DisabledGames_RetireTheInvitation()
    {
        await _service.RefreshAsync();
        _features.Disabled.Add(FeatureNames.Games);

        await _service.RefreshAsync();

        Assert.Empty(await _cards.GetVisibleCardsAsync());
    }
}
