using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Lists;

namespace Erinnerfant.ViewModels;

/// <summary>Runs the main action of a proactive card, used by the tasks tab.</summary>
public static class ProactiveCardPrimaryAction
{
    /// <summary>
    /// Calls the card's number and completes the card once the call started, opens its route, or otherwise runs
    /// <paramref name="otherwise"/>, e.g. to offer the secondary actions.
    /// </summary>
    public static async Task RunAsync(
        ProactiveCard card,
        ICardService cards,
        IPhoneCallLauncher phone,
        INavigationService navigation,
        Func<Task> otherwise)
    {
        ArgumentNullException.ThrowIfNull(card);
        var payload = card.PrimaryActionPayload;
        switch (card.PrimaryAction)
        {
            case ProactiveCardAction.Call when !string.IsNullOrWhiteSpace(payload):
                // Calling fulfills the reminder; a failed start keeps the card.
                if (await phone.CallAsync(payload))
                {
                    await cards.CompleteAsync(card.Id);
                }

                break;
            case ProactiveCardAction.Navigate when !string.IsNullOrWhiteSpace(payload):
                await navigation.GoToAsync(payload);
                break;
            case ProactiveCardAction.OpenPage when !string.IsNullOrWhiteSpace(payload):
                await navigation.PushAsync(payload);
                break;
            case ProactiveCardAction.OpenList when Guid.TryParse(payload, out var listId):
                await navigation.PushAsync(Routes.ListDetail, ListNavigation.CreateDetailParameters(listId));
                break;
            default:
                await otherwise();
                break;
        }
    }
}
