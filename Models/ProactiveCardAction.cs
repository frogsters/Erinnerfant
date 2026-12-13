namespace Erinnerfant.Models;

/// <summary>
/// Main action of a <see cref="ProactiveCard"/>, run on tap; stored as a number, so existing values must never change.
/// </summary>
public enum ProactiveCardAction
{
    /// <summary>No main action; a tap opens the secondary actions, if any.</summary>
    None = 0,

    /// <summary>Calls the phone number in <see cref="ProactiveCard.PrimaryActionPayload"/> directly.</summary>
    Call = 1,

    /// <summary>Navigates to the shell location in <see cref="ProactiveCard.PrimaryActionPayload"/>.</summary>
    Navigate = 2,

    /// <summary>Opens the list whose id is in <see cref="ProactiveCard.PrimaryActionPayload"/> (issue #86).</summary>
    OpenList = 3,

    /// <summary>Opens the registered page whose route is in <see cref="ProactiveCard.PrimaryActionPayload"/> (issue #90).</summary>
    OpenPage = 4
}
