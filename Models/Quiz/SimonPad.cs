namespace Erinnerfant.Models.Quiz;

/// <summary>
/// The four pads of "Klangfolge" (Simon-Says, issue #46), each with its own color, shape and tone, so the game can be
/// played without reading.
/// </summary>
public enum SimonPad
{
    /// <summary>Red pad with the tone C4.</summary>
    Red = 0,

    /// <summary>Blue pad with the tone E4.</summary>
    Blue = 1,

    /// <summary>Yellow pad with the tone G4.</summary>
    Yellow = 2,

    /// <summary>Green pad with the tone C5.</summary>
    Green = 3
}
