using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence of the <see cref="ProactiveCard"/>s of the central card system.
/// </summary>
public interface ICardRepository
{
    /// <summary>Inserts or updates a card.</summary>
    Task SaveAsync(ProactiveCard card);

    /// <summary>Gets a card by id, or <c>null</c> if it does not exist.</summary>
    Task<ProactiveCard?> GetAsync(Guid id);

    /// <summary>Gets the card a producer published under <paramref name="sourceKey"/>, or <c>null</c>.</summary>
    Task<ProactiveCard?> GetBySourceKeyAsync(string sourceKey);

    /// <summary>
    /// Gets the cards shown at <paramref name="nowUtc"/> (see <see cref="ProactiveCard.IsVisibleAt"/>) in chronological
    /// order, oldest first.
    /// </summary>
    Task<IReadOnlyList<ProactiveCard>> GetVisibleAsync(DateTime nowUtc);

    /// <summary>Gets the active or parked cards of one type, e.g. to retire those no longer due.</summary>
    Task<IReadOnlyList<ProactiveCard>> GetOpenByTypeAsync(ProactiveCardType cardType);

    /// <summary>Gets the cards the user dismissed since <paramref name="fromUtc"/>, e.g. for the same-day category cooldown.</summary>
    Task<IReadOnlyList<ProactiveCard>> GetDismissedSinceAsync(DateTime fromUtc);

    /// <summary>Gets the cards completed since <paramref name="fromUtc"/>, e.g. the tasks done today (issue #71).</summary>
    Task<IReadOnlyList<ProactiveCard>> GetCompletedSinceAsync(DateTime fromUtc);
}
