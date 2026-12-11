using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class CardFeedViewModelTests
{
    private readonly InMemoryCardRepository _repository = new();
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 14, 0, 0, TimeSpan.Zero));
    private readonly FakeCardAlertCoordinator _alerts = new();
    private readonly FakePhoneCallLauncher _phone = new();
    private readonly FakeNavigation _navigation = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly CardService _cards;
    private readonly CardFeedViewModel _feed;

    public CardFeedViewModelTests()
    {
        _cards = new CardService(_repository, _alerts, _time, NullLogger<CardService>.Instance);
        _feed = new CardFeedViewModel(_cards, _alerts, _phone, _navigation, _dialogs, new InlineUiDispatcher(), _time, NullLogger<CardFeedViewModel>.Instance);
    }

    [Fact]
    public async Task Load_ShowsTheVisibleCardsChronologically()
    {
        await PublishAsync("Erste");
        _time.Advance(TimeSpan.FromMinutes(1));
        await PublishAsync("Zweite");

        await _feed.LoadCommand.ExecuteAsync(null);

        Assert.True(_feed.HasCards);
        Assert.Equal(new[] { "Erste", "Zweite" }, _feed.Cards.Select(c => c.Title));
    }

    [Fact]
    public async Task WhileActive_NewCardsAppearWithoutReload()
    {
        _feed.Activate();
        await _feed.LoadCommand.ExecuteAsync(null);

        await PublishAsync("Neu");

        Assert.Equal("Neu", Assert.Single(_feed.Cards).Title);
    }

    [Fact]
    public async Task WhileScrolling_NewCardsAreHeldBackAndInsertedTogetherAfterwards()
    {
        _feed.Activate();
        await _feed.LoadCommand.ExecuteAsync(null);
        _feed.NotifyScrolled();

        await PublishAsync("Anna");
        await PublishAsync("Ben");

        Assert.Empty(_feed.Cards);
        Assert.True(_alerts.IsFeedScrolling);
        _time.Advance(CardFeedBuffer.DefaultQuietDelay);
        Assert.Equal(2, _feed.Cards.Count);
        Assert.Equal(new[] { true, false }, _alerts.ScrollReports);
    }

    [Fact]
    public async Task AfterDeactivate_ChangesAreNoLongerFollowed()
    {
        _feed.Activate();
        _feed.Deactivate();

        await PublishAsync("Neu");

        Assert.Empty(_feed.Cards);
    }

    [Fact]
    public void Deactivate_WhileScrolling_EndsTheScroll()
    {
        _feed.Activate();
        _feed.NotifyScrolled();

        _feed.Deactivate();

        Assert.False(_alerts.IsFeedScrolling);
    }

    [Fact]
    public async Task TapOnAContactCard_CallsAndCompletesIt()
    {
        _feed.Activate();
        await PublishAsync("Anna", ProactiveCardAction.Call, "0664 1234567");
        var card = Assert.Single(_feed.Cards);

        await card.RunPrimaryCommand.ExecuteAsync(null);

        Assert.Equal("0664 1234567", Assert.Single(_phone.Called));
        Assert.Empty(_feed.Cards);
    }

    [Fact]
    public async Task FailedCallStart_KeepsTheCard()
    {
        _phone.Result = false;
        _feed.Activate();
        await PublishAsync("Anna", ProactiveCardAction.Call, "0664 1234567");

        await _feed.Cards[0].RunPrimaryCommand.ExecuteAsync(null);

        Assert.Single(_feed.Cards);
    }

    [Fact]
    public async Task TapOnANavigationCard_OpensItsRoute()
    {
        _feed.Activate();
        await PublishAsync("Quiz", ProactiveCardAction.Navigate, "GamesPage");

        await _feed.Cards[0].RunPrimaryCommand.ExecuteAsync(null);

        Assert.Equal("GamesPage", Assert.Single(_navigation.Visited));
    }

    [Fact]
    public async Task TapWithoutMainAction_OffersTheSecondaryActions()
    {
        _feed.Activate();
        await PublishAsync("Hinweis");

        await _feed.Cards[0].RunPrimaryCommand.ExecuteAsync(null);

        Assert.Equal(new[] { AppResources.CardActionInfo, AppResources.CardActionLater, AppResources.CardActionDismiss }, _dialogs.LastOptions);
    }

    [Fact]
    public async Task SecondaryActions_OfferOnlyTheConfiguredActions()
    {
        _feed.Activate();
        await PublishAsync("Hinweis", secondary: ProactiveCardSecondaryActions.Dismiss);

        await _feed.Cards[0].ShowActionsCommand.ExecuteAsync(null);

        Assert.Equal(new[] { AppResources.CardActionDismiss }, _dialogs.LastOptions);
    }

    [Fact]
    public async Task Dismiss_RemovesTheCard()
    {
        _feed.Activate();
        await PublishAsync("Anna");
        _dialogs.Choice = AppResources.CardActionDismiss;

        await _feed.Cards[0].ShowActionsCommand.ExecuteAsync(null);

        Assert.Empty(_feed.Cards);
        Assert.Empty(await _cards.GetVisibleCardsAsync());
    }

    [Fact]
    public async Task Later_ParksTheCardForAFewHours()
    {
        _feed.Activate();
        await PublishAsync("Quiz");
        _dialogs.Choice = AppResources.CardActionLater;

        await _feed.Cards[0].ShowActionsCommand.ExecuteAsync(null);

        Assert.Empty(_feed.Cards);
        _time.Advance(CardService.DefaultParkDuration);
        await _feed.LoadCommand.ExecuteAsync(null);
        Assert.Single(_feed.Cards);
    }

    [Fact]
    public async Task Info_ShowsTheFullText()
    {
        _feed.Activate();
        await PublishAsync("Anna", detail: "Du hast Anna seit drei Wochen nicht angerufen.");
        _dialogs.Choice = AppResources.CardActionInfo;

        await _feed.Cards[0].ShowActionsCommand.ExecuteAsync(null);

        Assert.Equal(("Anna", "Du hast Anna seit drei Wochen nicht angerufen."), Assert.Single(_dialogs.Alerts));
        Assert.Single(_feed.Cards);
    }

    [Fact]
    public async Task CancelledActions_ChangeNothing()
    {
        _feed.Activate();
        await PublishAsync("Anna");

        await _feed.Cards[0].ShowActionsCommand.ExecuteAsync(null);

        Assert.Single(_feed.Cards);
        Assert.Empty(_dialogs.Alerts);
    }

    private Task<ProactiveCard> PublishAsync(
        string title,
        ProactiveCardAction action = ProactiveCardAction.None,
        string? payload = null,
        ProactiveCardSecondaryActions secondary = ProactiveCardSecondaryActions.Info | ProactiveCardSecondaryActions.Later | ProactiveCardSecondaryActions.Dismiss,
        string? detail = null) =>
        _cards.PublishAsync(new ProactiveCard
        {
            CardType = ProactiveCardType.General,
            Title = title,
            ShortText = $"Text zu {title}",
            DetailText = detail,
            PrimaryAction = action,
            PrimaryActionPayload = payload,
            SecondaryActions = secondary
        });
}
