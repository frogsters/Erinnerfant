namespace Erinnerfant.Services.Cards;

/// <summary>
/// Turns the due contact reminders (issue #18) into proactive cards: one person per card, a tap calls directly.
/// </summary>
public interface IContactReminderCardPublisher
{
    /// <summary>
    /// Publishes a card for each due reminder and completes the reminder cards that are no longer due. Never throws.
    /// </summary>
    Task PublishDueAsync(CancellationToken cancellationToken = default);
}
