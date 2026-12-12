using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// One "Blitzschnell" round (issue #47): the fixed level and its trial sequence, which is the same in every round of the
/// level.
/// </summary>
/// <param name="Level">The level parameters.</param>
/// <param name="Trials">The trials in their order.</param>
public sealed record ReactionTestRound(ReactionTestLevel Level, IReadOnlyList<ReactionTestTrial> Trials)
{
    /// <summary>Two waits in a row differ at least by this much, so the rhythm cannot be anticipated.</summary>
    public static readonly TimeSpan MinWaitChange = TimeSpan.FromMilliseconds(400);

    /// <summary>The calm time between the end of a yellow flash and the red field.</summary>
    public static readonly TimeSpan MinGapAfterFlash = TimeSpan.FromMilliseconds(500);

    /// <summary>Two places in a row are at least this far apart, so a moving field is clearly somewhere else.</summary>
    public const double MinPlaceDistance = 0.35;

    private const int WaitStepMs = 100;
    private const int MaxAttempts = 50;

    /// <summary>Gets the quiz type of every "Blitzschnell" round.</summary>
    public static QuizType QuizType => QuizType.ReactionTest;

    /// <summary>
    /// Creates the trial sequence of a level from its fixed seed: waits in 100 ms steps that never repeat closely, places
    /// in the middle or clearly apart, and yellow flashes that end well before the red field and never in the first trial.
    /// </summary>
    /// <param name="level">The level.</param>
    public static ReactionTestRound Create(ReactionTestLevel level)
    {
        ArgumentNullException.ThrowIfNull(level);
        var random = new Random(ReactionTestLevelCatalog.SeedFor(level.Level));
        var later = Enumerable.Range(1, level.TrialCount - 1).ToArray();
        random.Shuffle(later);
        var withFlash = later.Take(level.DistractorCount).ToHashSet();

        var trials = new List<ReactionTestTrial>(level.TrialCount);
        TimeSpan? previousWait = null;
        (double X, double Y) previousPlace = (0.5, 0.5);
        for (var index = 0; index < level.TrialCount; index++)
        {
            var wait = PickWait(random, level, previousWait);
            var place = level.MovesTarget ? PickPlace(random, previousPlace, index == 0) : (X: 0.5, Y: 0.5);
            ReactionTestFlash? flash = null;
            if (withFlash.Contains(index))
            {
                var latest = wait - MinGapAfterFlash - level.FlashDuration;
                var earliest = TimeSpan.FromMilliseconds(Math.Min(latest.TotalMilliseconds, wait.TotalMilliseconds * 0.3));
                var offset = TimeSpan.FromMilliseconds(Math.Round(earliest.TotalMilliseconds + (random.NextDouble() * (latest - earliest).TotalMilliseconds), MidpointRounding.ToZero));
                var flashPlace = PickPlace(random, place, isFirst: false);
                flash = new ReactionTestFlash(offset, flashPlace.X, flashPlace.Y);
            }

            trials.Add(new ReactionTestTrial(index, wait, place.X, place.Y, flash));
            previousWait = wait;
            previousPlace = place;
        }

        return new ReactionTestRound(level, trials);
    }

    private static TimeSpan PickWait(Random random, ReactionTestLevel level, TimeSpan? previous)
    {
        var steps = (int)((level.MaxWait - level.MinWait).TotalMilliseconds / WaitStepMs);
        var wait = level.MinWait;
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            wait = level.MinWait + TimeSpan.FromMilliseconds(random.Next(steps + 1) * WaitStepMs);
            if (previous is null || (wait - previous.Value).Duration() >= MinWaitChange)
            {
                break;
            }
        }

        return wait;
    }

    private static (double X, double Y) PickPlace(Random random, (double X, double Y) previous, bool isFirst)
    {
        (double X, double Y) place = (0.5, 0.5);
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            place = (random.Next(11) / 10.0, random.Next(11) / 10.0);
            if (isFirst || Distance(place, previous) >= MinPlaceDistance)
            {
                break;
            }
        }

        return place;
    }

    private static double Distance((double X, double Y) a, (double X, double Y) b) =>
        Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));
}
