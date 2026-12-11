using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Cards;

namespace Erinnerfant.ViewModels;

/// <summary>Runs the main action of a proactive card, shared by the diary feed and the start page hints.</summary>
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
            default:
                await otherwise();
                break;
        }
    }
}
