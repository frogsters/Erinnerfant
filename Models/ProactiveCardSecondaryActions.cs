namespace Erinnerfant.Models;

/// <summary>
/// Secondary actions of a <see cref="ProactiveCard"/>, offered by long press and the three-dot button; stored as a
/// number, so existing flags must never change.
/// </summary>
[Flags]
public enum ProactiveCardSecondaryActions
{
    /// <summary>No secondary actions: the three-dot button is hidden.</summary>
    None = 0,

    /// <summary>Removes the card for good.</summary>
    Dismiss = 1,

    /// <summary>Shows the card's full text.</summary>
    Info = 2,

    /// <summary>Parks the card for a few hours.</summary>
    Later = 4
}
