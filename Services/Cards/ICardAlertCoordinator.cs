using Erinnerfant.Models;

namespace Erinnerfant.Services.Cards;

/// <summary>
/// Announces newly published proactive cards by tone or notification following <see cref="CardAlertPolicy"/>.
/// </summary>
public interface ICardAlertCoordinator
{
    /// <summary>Gets a value indicating whether the user is scrolling the card feed right now.</summary>
    bool IsFeedScrolling { get; }

    /// <summary>Announces a newly published card. Never throws.</summary>
    Task AnnounceAsync(ProactiveCard card, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports whether the user scrolls the card feed; a tone held back while scrolling sounds once it stopped.
    /// Never throws.
    /// </summary>
    Task SetFeedScrollingAsync(bool isScrolling);

    /// <summary>Removes the notification of a card that is no longer shown. Never throws.</summary>
    void Withdraw(ProactiveCard card);
}
