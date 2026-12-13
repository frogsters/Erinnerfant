using Erinnerfant.Models;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Lists;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Cards;

/// <summary>
/// Default <see cref="ICardLaunchService"/> on the card system and the navigation.
/// </summary>
/// <remarks>It touches the UI, so its awaits deliberately continue on the calling thread.</remarks>
public sealed class CardLaunchService : ICardLaunchService
{
    private readonly ICardService _cards;
    private readonly INavigationService _navigation;
    private readonly IFeatureFlagService _features;
    private readonly ILogger<CardLaunchService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CardLaunchService"/> class.
    /// </summary>
    public CardLaunchService(ICardService cards, INavigationService navigation, IFeatureFlagService features, ILogger<CardLaunchService> logger)
    {
        _cards = cards;
        _navigation = navigation;
        _features = features;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task OpenAsync(Guid cardId)
    {
        var card = await _cards.GetAsync(cardId);
        var payload = card?.PrimaryActionPayload;
        switch (card?.PrimaryAction)
        {
            case ProactiveCardAction.OpenList when Guid.TryParse(payload, out var listId) && _features.IsEnabled(FeatureNames.Lists):
                // The tasks page stays below the list, so back returns to the open tasks.
                await _navigation.GoToAsync(Routes.Tasks);
                await _navigation.PushAsync(Routes.ListDetail, ListNavigation.CreateDetailParameters(listId));
                break;
            case ProactiveCardAction.OpenPage when !string.IsNullOrWhiteSpace(payload):
                await _navigation.PushAsync(payload);
                break;
            case ProactiveCardAction.Navigate when !string.IsNullOrWhiteSpace(payload):
                await _navigation.GoToAsync(payload);
                break;
            default:
                if (card is null)
                {
                    _logger.LogInformation("Card {CardId} of the tapped notification no longer exists; opening the tasks", cardId);
                }

                await _navigation.GoToAsync(Routes.Tasks);
                break;
        }
    }
}
