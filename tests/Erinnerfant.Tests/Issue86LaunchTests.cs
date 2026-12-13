using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Lists;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>The notification of a card opens the target of that card (issue #86), on cold and on warm start.</summary>
public sealed class Issue86LaunchTests
{
    private readonly CardService _cards;
    private readonly FakeNavigation _navigation = new();
    private readonly FakeFeatureFlagService _features = new();
    private readonly CardLaunchService _launch;

    public Issue86LaunchTests()
    {
        _cards = new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), TimeProvider.System, NullLogger<CardService>.Instance);
        _launch = new CardLaunchService(_cards, _navigation, _features, NullLogger<CardLaunchService>.Instance);
    }

    [Fact]
    public void TheLaunchIntent_IsParsedOnlyWithItsActionAndACardId()
    {
        var id = Guid.NewGuid();

        Assert.True(CardLaunch.TryParse(CardLaunch.Action, id.ToString(), out var parsed));
        Assert.Equal(id, parsed);
        Assert.False(CardLaunch.TryParse("android.intent.action.MAIN", id.ToString(), out _));
        Assert.False(CardLaunch.TryParse(CardLaunch.Action, "kaputt", out _));
        Assert.False(CardLaunch.TryParse(CardLaunch.Action, Guid.Empty.ToString(), out _));
        Assert.False(CardLaunch.TryParse(CardLaunch.Action, null, out _));
        Assert.False(CardLaunch.TryParse(null, null, out _));
    }

    [Fact]
    public void ThePendingLaunch_IsTakenOnceRaisesTheEventAndTheNewerRequestWins()
    {
        var coordinator = new PendingCardLaunchCoordinator();
        var raised = 0;
        coordinator.CardLaunchRequested += (_, _) => raised++;
        var older = Guid.NewGuid();
        var newer = Guid.NewGuid();

        Assert.False(coordinator.HasPending);
        coordinator.Request(older);
        coordinator.Request(newer);

        Assert.True(coordinator.HasPending);
        Assert.Equal(2, raised);
        Assert.True(coordinator.TryTake(out var taken));
        Assert.Equal(newer, taken);
        Assert.False(coordinator.TryTake(out _));
        Assert.Throws<ArgumentException>(() => coordinator.Request(Guid.Empty));
    }

    [Fact]
    public async Task AListHint_OpensItsListAboveTheTasks()
    {
        var listId = Guid.NewGuid();
        var card = await Publish(ProactiveCardAction.OpenList, listId.ToString());

        await _launch.OpenAsync(card.Id);

        Assert.Equal([Routes.Tasks], _navigation.Visited);
        var (route, parameters) = Assert.Single(_navigation.Pushed);
        Assert.Equal(Routes.ListDetail, route);
        Assert.Equal(listId, parameters![ListNavigation.ListIdParameter]);
    }

    [Fact]
    public async Task AListHint_OpensOnlyTheTasksWhileTheListsAreSwitchedOff()
    {
        _features.Disabled.Add(FeatureNames.Lists);
        var card = await Publish(ProactiveCardAction.OpenList, Guid.NewGuid().ToString());

        await _launch.OpenAsync(card.Id);

        Assert.Equal([Routes.Tasks], _navigation.Visited);
        Assert.Empty(_navigation.Pushed);
    }

    [Fact]
    public async Task ANavigationCard_OpensItsRoute()
    {
        var card = await Publish(ProactiveCardAction.Navigate, Routes.Games);

        await _launch.OpenAsync(card.Id);

        Assert.Equal([Routes.Games], _navigation.Visited);
    }

    [Theory]
    [InlineData(ProactiveCardAction.Call, "0664 1234567")]
    [InlineData(ProactiveCardAction.None, null)]
    [InlineData(ProactiveCardAction.OpenList, "keine-id")]
    public async Task OtherCards_OpenTheTasksAndNeverStartACall(ProactiveCardAction action, string? payload)
    {
        var card = await Publish(action, payload);

        await _launch.OpenAsync(card.Id);

        Assert.Equal([Routes.Tasks], _navigation.Visited);
        Assert.Empty(_navigation.Pushed);
    }

    [Fact]
    public async Task ACardThatIsGone_OpensTheTasks()
    {
        await _launch.OpenAsync(Guid.NewGuid());

        Assert.Equal([Routes.Tasks], _navigation.Visited);
    }

    [Fact]
    public async Task ARetiredHint_StillOpensItsList()
    {
        var listId = Guid.NewGuid();
        var card = await Publish(ProactiveCardAction.OpenList, listId.ToString());
        await _cards.CompleteAsync(card.Id);

        await _launch.OpenAsync(card.Id);

        Assert.Equal(listId, _navigation.Pushed.Single().Parameters![ListNavigation.ListIdParameter]);
    }

    [Fact]
    public async Task TheCardOfAListHint_OpensItsListWhenTapped()
    {
        var listId = Guid.NewGuid();
        var card = await Publish(ProactiveCardAction.OpenList, listId.ToString());
        var otherwise = 0;

        await ProactiveCardPrimaryAction.RunAsync(card, _cards, new FakePhoneCallLauncher(), _navigation, () =>
        {
            otherwise++;
            return Task.CompletedTask;
        });

        Assert.Equal(0, otherwise);
        var (route, parameters) = Assert.Single(_navigation.Pushed);
        Assert.Equal(Routes.ListDetail, route);
        Assert.Equal(listId, parameters![ListNavigation.ListIdParameter]);
    }

    [Fact]
    public void TheAndroidNotification_CarriesTheCardAndAUniqueImmutableRequestCode()
    {
        var service = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "AndroidCardAlertService.cs"));

        Assert.Contains(".SetAction(CardLaunch.Action)", service, StringComparison.Ordinal);
        Assert.Contains(".PutExtra(CardLaunch.CardIdExtra, card.Id.ToString())", service, StringComparison.Ordinal);
        Assert.Contains("var notificationId = CardNotificationIds.For(card);", service, StringComparison.Ordinal);
        Assert.Contains("PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent", service, StringComparison.Ordinal);
        Assert.Contains("Manager.Notify(notificationId, notification);", service, StringComparison.Ordinal);
    }

    [Fact]
    public void TheActivity_ForwardsTheLaunchOnColdAndWarmStart()
    {
        var activity = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MainActivity.cs"));

        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(activity, @"ForwardCardLaunchRequest\((Intent|intent)\);").Count);
        Assert.Contains("OnNewIntent", activity, StringComparison.Ordinal);
        Assert.Contains("GetService<IPendingCardLaunchCoordinator>()?.Request(cardId)", activity, StringComparison.Ordinal);
    }

    [Fact]
    public void TheCoordinator_OpensTheLaunchLazilyWithoutTheCardSystemInItsConstructor()
    {
        var coordinator = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "AppAccessCoordinator.cs"));

        Assert.Contains("IPendingCardLaunchCoordinator pendingCardLaunches", coordinator, StringComparison.Ordinal);
        Assert.Contains("_services.GetRequiredService<ICardLaunchService>()", coordinator, StringComparison.Ordinal);
    }

    private Task<ProactiveCard> Publish(ProactiveCardAction action, string? payload) =>
        _cards.PublishAsync(new ProactiveCard
        {
            SourceKey = Guid.NewGuid().ToString(),
            CardType = ProactiveCardType.CheckIn,
            Title = "Kleiner Gruß",
            ShortText = "Text",
            PrimaryAction = action,
            PrimaryActionPayload = payload
        });
}
