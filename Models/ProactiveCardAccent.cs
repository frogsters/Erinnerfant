namespace Erinnerfant.Models;

/// <summary>
/// Color accent of a <see cref="ProactiveCard"/>'s type icon, mapped to palette colors that meet the contrast rules;
/// stored as a number, so existing values must never change.
/// </summary>
public enum ProactiveCardAccent
{
    /// <summary>The app's primary color.</summary>
    Primary = 0,

    /// <summary>The calm secondary text color.</summary>
    Calm = 1,

    /// <summary>The danger color for urgent hints.</summary>
    Alert = 2
}
