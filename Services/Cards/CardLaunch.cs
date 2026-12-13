namespace Erinnerfant.Services.Cards;

/// <summary>
/// Contract between the notification of a proactive card and the app it launches (issue #86): a tap opens the target of
/// that very card, not just the app.
/// </summary>
public static class CardLaunch
{
    /// <summary>Intent action of the card notification.</summary>
    public const string Action = "at.erinnerfant.app.action.OPEN_CARD";

    /// <summary>Intent extra carrying the <see cref="Models.ProactiveCard.Id"/> as string.</summary>
    public const string CardIdExtra = "at.erinnerfant.app.extra.CARD_ID";

    /// <summary>Gets the card to open from the launch <paramref name="action"/> and its <paramref name="cardId"/> extra.</summary>
    /// <returns><c>true</c> if the app was launched from the notification of a card.</returns>
    public static bool TryParse(string? action, string? cardId, out Guid id)
    {
        id = Guid.Empty;
        return string.Equals(action, Action, StringComparison.Ordinal)
            && Guid.TryParse(cardId, out id)
            && id != Guid.Empty;
    }
}
