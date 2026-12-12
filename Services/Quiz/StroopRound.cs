using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// One "Startampel" round (issue #45): the fixed level and its task sequence, which is the same in every round of the
/// level.
/// </summary>
/// <param name="Level">The level parameters.</param>
/// <param name="Trials">The tasks in their order.</param>
public sealed record StroopRound(StroopLevel Level, IReadOnlyList<StroopTrial> Trials)
{
    /// <summary>The four colors in their fixed order on the buttons of the levels without shuffling.</summary>
    public static readonly IReadOnlyList<StroopColor> Colors = [StroopColor.Red, StroopColor.Blue, StroopColor.Green, StroopColor.Yellow];

    /// <summary>Gets the quiz type of every "Startampel" round.</summary>
    public static QuizType QuizType => QuizType.Stroop;

    /// <summary>
    /// Creates the task sequence of a level from its fixed seed: the ink never repeats twice in a row, the incongruent
    /// words and the same-color traps match the level exactly and the first task is always congruent.
    /// </summary>
    /// <param name="level">The level.</param>
    public static StroopRound Create(StroopLevel level)
    {
        ArgumentNullException.ThrowIfNull(level);
        var random = new Random(StroopLevelCatalog.SeedFor(level.Level));
        var later = Enumerable.Range(1, level.TrialCount - 1).ToArray();
        random.Shuffle(later);
        var incongruent = later.Take(level.IncongruentCount).ToArray();
        var traps = incongruent.Take(level.SameColorTrapCount).ToHashSet();
        var isIncongruent = incongruent.ToHashSet();

        var trials = new List<StroopTrial>(level.TrialCount);
        StroopColor? previousInk = null;
        for (var index = 0; index < level.TrialCount; index++)
        {
            var ink = Pick(random, Colors.Where(c => c != previousInk));
            var isTrap = traps.Contains(index);
            var word = !isIncongruent.Contains(index) ? ink
                : isTrap ? previousInk!.Value
                : Pick(random, Colors.Where(c => c != ink && c != previousInk));
            var lights = level.HasVaryingLights ? random.Next(level.MinLights, level.MaxLights + 1) : level.MaxLights;
            var buttons = Colors.ToArray();
            if (level.ShufflesButtons)
            {
                random.Shuffle(buttons);
            }

            trials.Add(new StroopTrial(index, word, ink, lights, buttons, isTrap));
            previousInk = ink;
        }

        return new StroopRound(level, trials);
    }

    private static StroopColor Pick(Random random, IEnumerable<StroopColor> candidates)
    {
        var options = candidates.ToArray();
        return options[random.Next(options.Length)];
    }
}
