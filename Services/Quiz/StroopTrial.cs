using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// One task of a "Startampel" round (issue #45): the starting lights lit before it, the color word, the ink it is
/// written in and the order of the four color buttons.
/// </summary>
/// <param name="Index">The position in the round, starting at 0.</param>
/// <param name="Word">The color the word names.</param>
/// <param name="Ink">The color the word is written in: the right answer.</param>
/// <param name="Lights">The starting lights lit before the word appears.</param>
/// <param name="Buttons">The four color buttons in their order on screen.</param>
/// <param name="IsSameColorTrap">Whether the word names the ink color of the task before.</param>
public sealed record StroopTrial(int Index, StroopColor Word, StroopColor Ink, int Lights, IReadOnlyList<StroopColor> Buttons, bool IsSameColorTrap)
{
    /// <summary>Gets a value indicating whether the word is written in the color it names.</summary>
    public bool IsCongruent => Word == Ink;
}
