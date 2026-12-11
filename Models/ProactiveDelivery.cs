using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// One proactive card the periodic worker (issue #22) delivered. The ledger survives app restarts, so the global budget
/// (per hour and per day) holds across restarts, and the rotation knows whom it suggested lately.
/// </summary>
public class ProactiveDelivery
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the id of the delivered <see cref="ProactiveCard"/>.</summary>
    public Guid CardId { get; set; }

    /// <summary>Gets or sets the category of the card.</summary>
    public ProactiveCardType CardType { get; set; }

    /// <summary>Gets or sets the card's source key.</summary>
    public string? SourceKey { get; set; }

    /// <summary>Gets or sets what the card is about, e.g. the <see cref="SocialContact"/> of a call reminder, or <c>null</c>.</summary>
    [Indexed]
    public Guid? SubjectId { get; set; }

    /// <summary>Gets or sets when the card was delivered, in UTC.</summary>
    [Indexed]
    public DateTime DeliveredAtUtc { get; set; }
}
