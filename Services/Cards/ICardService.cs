using Erinnerfant.Models;

namespace Erinnerfant.Services.Cards;

/// <summary>
/// The central card system (issue #24): producers only publish <see cref="ProactiveCard"/> data here, the tasks tab shows
/// the visible cards in chronological order and the user dismisses, parks or completes them.
/// </summary>
public interface ICardService
{
    /// <summary>Raised after cards were published or changed; may be raised on any thread.</summary>
    event EventHandler? CardsChanged;

    /// <summary>
    /// Publishes a card. A card with the <see cref="ProactiveCard.SourceKey"/> of an existing card updates that card's
    /// content but keeps its id, position and state, so a dismissed card stays dismissed. Only new cards are announced
    /// by tone or notification. The short text is pre-truncated with <see cref="CardText.PreTruncate"/>.
    /// </summary>
    /// <param name="card">The card data; its title is required.</param>
    /// <param name="cancellationToken">Cancels the announcement.</param>
    /// <returns>The stored card.</returns>
    Task<ProactiveCard> PublishAsync(ProactiveCard card, CancellationToken cancellationToken = default);

    /// <summary>
    /// Publishes a card like <see cref="PublishAsync"/>, but for a producer that wants an existing card of the same
    /// <see cref="ProactiveCard.SourceKey"/> to take the new content and be announced again, so a repeated reminder
    /// replaces the earlier one instead of adding another (issue #86). A card completed or retired meanwhile becomes
    /// active again; a dismissed card stays dismissed and a parked card stays parked. The announcement of a renewed
    /// card reuses the notification of the card, see <see cref="CardNotificationIds"/>.
    /// </summary>
    /// <param name="card">The card data; its title is required.</param>
    /// <param name="cancellationToken">Cancels the announcement.</param>
    /// <returns>The stored card.</returns>
    Task<ProactiveCard> RenewAsync(ProactiveCard card, CancellationToken cancellationToken = default);

    /// <summary>Gets the card with <paramref name="cardId"/> in any state, or <c>null</c>.</summary>
    Task<ProactiveCard?> GetAsync(Guid cardId);

    /// <summary>Gets the card published under <paramref name="sourceKey"/> in any state, or <c>null</c>.</summary>
    Task<ProactiveCard?> FindBySourceKeyAsync(string sourceKey);

    /// <summary>
    /// Gets the cards the user dismissed since <paramref name="fromUtc"/>; producers use it to leave a category alone for
    /// the rest of the day after a dismiss.
    /// </summary>
    Task<IReadOnlyList<ProactiveCard>> GetDismissedSinceAsync(DateTime fromUtc);

    /// <summary>Gets the cards completed since <paramref name="fromUtc"/>, e.g. the tasks done today (issue #71).</summary>
    Task<IReadOnlyList<ProactiveCard>> GetCompletedSinceAsync(DateTime fromUtc);

    /// <summary>Gets the visible cards, oldest first, see <see cref="ProactiveCard.IsVisibleAt"/>.</summary>
    Task<IReadOnlyList<ProactiveCard>> GetVisibleCardsAsync();

    /// <summary>Removes a card for good; unknown ids are ignored.</summary>
    Task DismissAsync(Guid cardId);

    /// <summary>Hides a card for <paramref name="duration"/>, by default a few hours; unknown ids are ignored.</summary>
    Task ParkAsync(Guid cardId, TimeSpan? duration = null);

    /// <summary>Marks a card as done, e.g. after its contact was called; unknown ids are ignored.</summary>
    Task CompleteAsync(Guid cardId);

    /// <summary>
    /// Takes back a dismiss or a "Later" (issue #152): a dismissed or parked card is shown again, at its original place.
    /// Cards in any other state and unknown ids are left unchanged.
    /// </summary>
    /// <returns><c>true</c> if the card was restored.</returns>
    Task<bool> RestoreAsync(Guid cardId);

    /// <summary>
    /// Completes the open cards of <paramref name="cardType"/> whose source key is not in <paramref name="currentSourceKeys"/>,
    /// e.g. reminders that are no longer due.
    /// </summary>
    /// <returns>The number of retired cards.</returns>
    Task<int> RetireAsync(ProactiveCardType cardType, IReadOnlyCollection<string> currentSourceKeys);
}
