namespace Erinnerfant.Services.Cards;

/// <summary>
/// Opens the target of a proactive card from outside the card feed, e.g. after a tap on its notification (issue #86).
/// Unlike a tap on the card itself it never starts a phone call.
/// </summary>
public interface ICardLaunchService
{
    /// <summary>
    /// Opens the target of the card: the list of a list hint, the route of a navigation card, otherwise the tasks page,
    /// which also shows a card that was retired meanwhile. Call it on the UI thread.
    /// </summary>
    /// <param name="cardId">The id of the card.</param>
    Task OpenAsync(Guid cardId);
}
