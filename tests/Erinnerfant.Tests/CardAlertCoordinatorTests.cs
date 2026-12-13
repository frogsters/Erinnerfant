using Erinnerfant.Models;
using Erinnerfant.Services.Cards;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Guards the foreground tone and background notification rules of issue #24.</summary>
public sealed class CardAlertCoordinatorTests
{
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 14, 0, 0, TimeSpan.Zero));
    private readonly FakeCardAlertService _platform = new();
    private readonly FakeSettingsService _settings = new();
    private readonly CardAlertCoordinator _coordinator;

    public CardAlertCoordinatorTests()
    {
        _coordinator = new CardAlertCoordinator(_platform, _settings, _time, NullLogger<CardAlertCoordinator>.Instance);
    }

    [Theory]
    [InlineData(false, false, false, CardAlertKind.Notification)]
    [InlineData(false, true, true, CardAlertKind.Notification)]
    [InlineData(true, false, false, CardAlertKind.Tone)]
    [InlineData(true, true, false, CardAlertKind.DeferredTone)]
    [InlineData(true, false, true, CardAlertKind.None)]
    [InlineData(true, true, true, CardAlertKind.None)]
    public void Policy_SoundsOnlyInTheForegroundWhenNotScrollingAndNotMuted(bool foreground, bool scrolling, bool muted, CardAlertKind expected)
    {
        Assert.Equal(expected, CardAlertPolicy.Decide(foreground, scrolling, muted));
    }

    [Fact]
    public async Task Foreground_PlaysTheTone()
    {
        await _coordinator.AnnounceAsync(Card());

        Assert.Equal(1, _platform.ToneCount);
        Assert.Empty(_platform.Notifications);
    }

    [Fact]
    public async Task Background_ShowsANotificationEvenWhenTheToneIsMuted()
    {
        _platform.IsAppInForeground = false;
        _settings.Save(new AppSettings(MuteCardTones: true));
        var card = Card();

        await _coordinator.AnnounceAsync(card);

        Assert.Same(card, Assert.Single(_platform.Notifications));
        Assert.Equal(0, _platform.ToneCount);
    }

    [Fact]
    public async Task MutedTone_StaysSilentInTheForeground()
    {
        _settings.Save(new AppSettings(MuteCardTones: true));

        await _coordinator.AnnounceAsync(Card());

        Assert.Equal(0, _platform.ToneCount);
        Assert.Empty(_platform.Notifications);
    }

    [Fact]
    public async Task WhileScrolling_TheToneWaitsUntilScrollingStopped()
    {
        await _coordinator.SetFeedScrollingAsync(true);

        await _coordinator.AnnounceAsync(Card());
        await _coordinator.AnnounceAsync(Card());

        Assert.True(_coordinator.IsFeedScrolling);
        Assert.Equal(0, _platform.ToneCount);
        await _coordinator.SetFeedScrollingAsync(false);
        Assert.Equal(1, _platform.ToneCount);
        await _coordinator.SetFeedScrollingAsync(false);
        Assert.Equal(1, _platform.ToneCount);
    }

    [Fact]
    public async Task DeferredTone_IsDroppedWhenMutedMeanwhile()
    {
        await _coordinator.SetFeedScrollingAsync(true);
        await _coordinator.AnnounceAsync(Card());

        _settings.Save(new AppSettings(MuteCardTones: true));
        await _coordinator.SetFeedScrollingAsync(false);

        Assert.Equal(0, _platform.ToneCount);
    }

    [Fact]
    public async Task ABatchOfCards_SoundsOnce()
    {
        await _coordinator.AnnounceAsync(Card());
        await _coordinator.AnnounceAsync(Card());
        _time.Advance(CardAlertPolicy.MinimumToneInterval - TimeSpan.FromSeconds(1));
        await _coordinator.AnnounceAsync(Card());

        Assert.Equal(1, _platform.ToneCount);
        _time.Advance(TimeSpan.FromSeconds(1));
        await _coordinator.AnnounceAsync(Card());
        Assert.Equal(2, _platform.ToneCount);
    }

    [Fact]
    public async Task FailingPlatform_NeverThrows()
    {
        _platform.Failure = new InvalidOperationException("no audio");

        await _coordinator.AnnounceAsync(Card());
        _platform.IsAppInForeground = false;
        await _coordinator.AnnounceAsync(Card());
    }

    [Fact]
    public void Withdraw_CancelsTheNotification()
    {
        var card = Card();

        _coordinator.Withdraw(card);

        Assert.Equal(card.Id, Assert.Single(_platform.Cancelled));
    }

    private static ProactiveCard Card() => new() { Id = Guid.NewGuid(), Title = "Anna", ShortText = "Ruf doch Anna an." };
}
