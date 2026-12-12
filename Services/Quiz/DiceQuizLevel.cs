namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The fixed parameters of one "Durchgerüttelt" level (issue #35); a level number always stands for exactly these.
/// </summary>
/// <param name="Level">The level number, starting at 1.</param>
/// <param name="ItemCount">How many items are remembered: dice, symbols, colors, words or sounds (digits + 1 for numbers).</param>
/// <param name="DistractorCount">How many intermediate questions come before the recall.</param>
/// <param name="ViewingTime">How long the items are shown; the player may go on earlier.</param>
public sealed record DiceQuizLevel(int Level, int ItemCount, int DistractorCount, TimeSpan ViewingTime);
