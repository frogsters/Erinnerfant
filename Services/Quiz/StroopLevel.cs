namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The fixed parameters of one "Startampel" level (issue #45). A level number always stands for exactly these
/// parameters and the same task sequence, so scores stay comparable over weeks (issue #26).
/// </summary>
/// <param name="Level">The level number, from 1 to <see cref="StroopLevelCatalog.MaxLevel"/>.</param>
/// <param name="TrialCount">The number of color words of one round.</param>
/// <param name="IncongruentCount">The color words written in another color than they name.</param>
/// <param name="SameColorTrapCount">
/// The incongruent color words that name the ink color of the task before, so the color just tapped tempts again.
/// </param>
/// <param name="MinLights">The fewest starting lights lit before a word appears.</param>
/// <param name="MaxLights">The most starting lights lit before a word appears, at most <see cref="GantryLights"/>.</param>
/// <param name="LightInterval">The time between two starting lights and before the lights go out.</param>
/// <param name="ResponseWindow">How long a color word waits for an answer.</param>
/// <param name="ShufflesButtons">Whether the four color buttons change their places from task to task.</param>
/// <param name="ReferenceReactionTime">The reaction time of a confident player; faster answers get the full speed share.</param>
public sealed record StroopLevel(
    int Level,
    int TrialCount,
    int IncongruentCount,
    int SameColorTrapCount,
    int MinLights,
    int MaxLights,
    TimeSpan LightInterval,
    TimeSpan ResponseWindow,
    bool ShufflesButtons,
    TimeSpan ReferenceReactionTime)
{
    /// <summary>The lamps on the starting gantry: five, like in Formula 1.</summary>
    public const int GantryLights = 5;

    /// <summary>Gets the color words written in the color they name.</summary>
    public int CongruentCount => TrialCount - IncongruentCount;

    /// <summary>Gets a value indicating whether the number of starting lights changes from task to task.</summary>
    public bool HasVaryingLights => MinLights != MaxLights;
}
