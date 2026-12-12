namespace Erinnerfant.Models.Quiz;

/// <summary>
/// The interchangeable stimulus of the "Durchgerüttelt" (issue #35); stored as a number, so existing values must never change.
/// </summary>
public enum DiceQuizMode
{
    /// <summary>Dice with their faces.</summary>
    Dice = 0,

    /// <summary>Pictures and symbols, e.g. elephant, bee or horse.</summary>
    Symbols = 1,

    /// <summary>Colors with their names.</summary>
    Colors = 2,

    /// <summary>A number combination.</summary>
    Numbers = 3,

    /// <summary>Short everyday words.</summary>
    Words = 4,

    /// <summary>Animal sounds, for players with poor eyesight.</summary>
    AnimalSounds = 5
}
