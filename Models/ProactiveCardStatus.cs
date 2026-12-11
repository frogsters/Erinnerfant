namespace Erinnerfant.Models;

/// <summary>
/// Life cycle of a <see cref="ProactiveCard"/>; stored as a number, so existing values must never change.
/// </summary>
public enum ProactiveCardStatus
{
    /// <summary>The card is shown in the feed.</summary>
    Active = 0,

    /// <summary>The user swiped the card away; it is not shown again.</summary>
    Dismissed = 1,

    /// <summary>The user chose "Later"; the card returns at <see cref="ProactiveCard.ParkedUntilUtc"/>.</summary>
    Parked = 2,

    /// <summary>The card's purpose is fulfilled, e.g. the contact was called, or it is no longer due.</summary>
    Completed = 3
}
