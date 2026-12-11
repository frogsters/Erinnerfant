using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// One proactive hint of the central card system (issue #24), shown at the top of the diary. Producers such as
/// the periodic worker (#22) or the quiz invitations (#26, #27) only publish card data; the card system decides how
/// and when it is shown, sounded or notified.
/// </summary>
public class ProactiveCard
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the producer's stable key, e.g. one contact on one day; publishing a card with the key of an
    /// existing card updates that card instead of adding a second one.
    /// </summary>
    [Indexed]
    public string? SourceKey { get; set; }

    /// <summary>Gets or sets the kind of card.</summary>
    [Indexed]
    public ProactiveCardType CardType { get; set; }

    /// <summary>Gets or sets an optional finer category of the producer, e.g. a contact group.</summary>
    public string? Category { get; set; }

    /// <summary>Gets or sets the bold one-line title.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Gets or sets the short description, pre-truncated to about 80 characters at a word boundary.</summary>
    public string ShortText { get; set; } = string.Empty;

    /// <summary>Gets or sets the optional full text shown by the info action.</summary>
    public string? DetailText { get; set; }

    /// <summary>Gets or sets the path or URI of the photo shown on the left, e.g. a contact photo.</summary>
    public string? AvatarPath { get; set; }

    /// <summary>Gets or sets the icon glyph shown on the left when there is no photo.</summary>
    public string? IconGlyph { get; set; }

    /// <summary>Gets or sets the color accent of the icon.</summary>
    public ProactiveCardAccent Accent { get; set; }

    /// <summary>Gets or sets when the card was first published, in UTC; cards are shown in this order.</summary>
    [Indexed]
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>Gets or sets when the card was last changed, in UTC.</summary>
    public DateTime UpdatedAtUtc { get; set; }

    /// <summary>Gets or sets the main action, run on tap.</summary>
    public ProactiveCardAction PrimaryAction { get; set; }

    /// <summary>Gets or sets the argument of <see cref="PrimaryAction"/>, e.g. the phone number or the route.</summary>
    public string? PrimaryActionPayload { get; set; }

    /// <summary>Gets or sets the secondary actions offered by long press and the three-dot button.</summary>
    public ProactiveCardSecondaryActions SecondaryActions { get; set; }

    /// <summary>Gets or sets the life cycle state.</summary>
    [Indexed]
    public ProactiveCardStatus Status { get; set; }

    /// <summary>Gets or sets until when a <see cref="ProactiveCardStatus.Parked"/> card is hidden, in UTC.</summary>
    public DateTime? ParkedUntilUtc { get; set; }

    /// <summary>Gets a value indicating whether the card is shown at <paramref name="nowUtc"/>: active, or parked and due again.</summary>
    public bool IsVisibleAt(DateTime nowUtc) =>
        Status == ProactiveCardStatus.Active
        || (Status == ProactiveCardStatus.Parked && (ParkedUntilUtc is null || ParkedUntilUtc <= nowUtc));
}
