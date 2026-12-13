using Erinnerfant.Data;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Proactive;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Default <see cref="IAdaptiveEngine"/> with fixed, transparent rules, so caregivers can follow every level change.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>
/// Two finished rounds in a row at the current level with at least <see cref="RaiseScore"/> raise the level, as long as
/// none of their relative values (issue #57) is above <see cref="RaiseMaxRelativeValue"/>.
/// </item>
/// <item>An unfinished round or one below <see cref="EaseScore"/> lowers it.</item>
/// <item><see cref="AbortWarningCount"/> aborts since the latest round lower it as a soft warning signal.</item>
/// <item>
/// A latest round on a level chosen by hand is damped (issue #57): the current level stays the recommended one of that
/// round; on a higher level a finished round of at least <see cref="EaseScore"/> raises it by one only, a weaker or
/// unfinished one keeps it; on a lower level a finished round of at least <see cref="EaseScore"/> keeps it, a weaker or
/// unfinished one eases below the level played.
/// </item>
/// <item>
/// The levels beyond the standard ones unlock only while the latest <see cref="StableRounds"/> rounds were all finished
/// with at least <see cref="StableHighScore"/> at level <see cref="StableMinimumLevel"/> or higher.
/// </item>
/// </list>
/// </remarks>
public sealed class AdaptiveEngine : IAdaptiveEngine
{
    /// <summary>The score two rounds in a row need to raise the level.</summary>
    public const double RaiseScore = 80;

    /// <summary>A round below this score lowers the level.</summary>
    public const double EaseScore = 45;

    /// <summary>
    /// The highest relative value (issue #57) a round may have to count as strong, i.e. at most twice the reference time,
    /// moves or tolerance of its level; rounds without relative values are not limited.
    /// </summary>
    public const double RaiseMaxRelativeValue = 2.0;

    /// <summary>The aborts since the latest round that lower the level.</summary>
    public const int AbortWarningCount = 2;

    /// <summary>The score every one of the latest rounds needs to unlock the extension.</summary>
    public const double StableHighScore = 85;

    /// <summary>The number of latest rounds that must be stably high to unlock the extension.</summary>
    public const int StableRounds = 5;

    /// <summary>The level every one of the latest rounds must at least have to unlock the extension.</summary>
    public const int StableMinimumLevel = 8;

    /// <summary>The weight of the newest score in the running dimension score.</summary>
    public const double RunningScoreWeight = 0.3;

    /// <summary>The score a dimension without recent scores counts with when choosing a game.</summary>
    public const double NeutralScore = 50;

    /// <summary>How far back aborts count as warning signals.</summary>
    public static readonly TimeSpan AbortWindow = TimeSpan.FromDays(7);

    /// <summary>How far back scores count for the running dimension scores.</summary>
    public static readonly TimeSpan RunningScoreWindow = TimeSpan.FromDays(30);

    private readonly IScoreRepository _scores;
    private readonly IQuizControlRepository _controls;
    private readonly IRandomProvider _random;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="AdaptiveEngine"/> class.
    /// </summary>
    public AdaptiveEngine(IScoreRepository scores, IQuizControlRepository controls, IRandomProvider random, TimeProvider timeProvider)
    {
        _scores = scores;
        _controls = controls;
        _random = random;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Gets a value indicating whether the latest rounds, newest first, are stably high enough to unlock the extension.
    /// </summary>
    public static bool IsStablyHigh(IReadOnlyList<ScoreEntry> latest)
    {
        ArgumentNullException.ThrowIfNull(latest);
        return latest.Count >= StableRounds
            && latest.Take(StableRounds).All(s => s.IsCompleted && s.ScoreValue >= StableHighScore && s.DifficultyLevel >= StableMinimumLevel);
    }

    /// <inheritdoc />
    public async Task<QuizRecommendation> RecommendAsync(QuizType quizType, CancellationToken cancellationToken = default)
    {
        var definition = QuizCatalog.Get(quizType);
        var control = await _controls.GetAsync(quizType).ConfigureAwait(false);
        var latest = await _scores.GetLatestScoresAsync(quizType, StableRounds).ConfigureAwait(false);
        var unlocked = IsStablyHigh(latest);
        var maxSelectable = definition.GetMaxSelectableLevel(unlocked);

        QuizRecommendation Recommend(int level, QuizRecommendationReason reason, int max) =>
            new(quizType, Math.Clamp(level, 1, max), max, unlocked, reason);

        if (control.ManualLevel is { } manual)
        {
            return Recommend(manual, QuizRecommendationReason.ManualOverride, definition.MaxLevel);
        }

        if (latest.Count == 0)
        {
            return Recommend(1, QuizRecommendationReason.FirstRound, maxSelectable);
        }

        var newest = latest[0];
        var current = GetCurrentLevel(newest);
        if (control.IsAdaptationPaused)
        {
            return Recommend(current, QuizRecommendationReason.Paused, maxSelectable);
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var abortsSince = newest.RecordedAtUtc > nowUtc - AbortWindow ? newest.RecordedAtUtc : nowUtc - AbortWindow;
        var aborts = await _scores.GetAbortsAsync(abortsSince, quizType).ConfigureAwait(false);
        if (aborts.Count(a => a.RecordedAtUtc > newest.RecordedAtUtc) >= AbortWarningCount)
        {
            return Recommend(current - 1, QuizRecommendationReason.EasedAfterAborts, maxSelectable);
        }

        var isSucceeded = newest.IsCompleted && newest.ScoreValue >= EaseScore;
        if (newest.IsManualLevel && current != newest.DifficultyLevel)
        {
            return newest.DifficultyLevel > current
                ? isSucceeded
                    ? Recommend(current + 1, QuizRecommendationReason.RaisedAfterManualLevel, maxSelectable)
                    : Recommend(current, QuizRecommendationReason.KeptAfterManualLevel, maxSelectable)
                : isSucceeded
                    ? Recommend(current, QuizRecommendationReason.KeptAfterManualLevel, maxSelectable)
                    : Recommend(newest.DifficultyLevel - 1, QuizRecommendationReason.Eased, maxSelectable);
        }

        if (!isSucceeded)
        {
            return Recommend(current - 1, QuizRecommendationReason.Eased, maxSelectable);
        }

        var isStrong = latest.Count >= 2
            && latest.Take(2).All(s => s.DifficultyLevel == current && s.IsCompleted && s.ScoreValue >= RaiseScore && IsWithinReference(s));
        return isStrong && current < maxSelectable
            ? Recommend(current + 1, QuizRecommendationReason.Raised, maxSelectable)
            : Recommend(current, QuizRecommendationReason.Kept, maxSelectable);
    }

    /// <summary>
    /// Gets the level a round leaves as the current one: the recommended level of a round on a level chosen by hand, so
    /// a single manual jump never moves the adaptation by itself, otherwise the level played; older rows without a
    /// recommended level count with the level played.
    /// </summary>
    public static int GetCurrentLevel(ScoreEntry newest)
    {
        ArgumentNullException.ThrowIfNull(newest);
        return newest.IsManualLevel && newest.RecommendedLevel is { } recommended ? recommended : newest.DifficultyLevel;
    }

    /// <summary>
    /// Gets a value indicating whether none of the round's relative values is above <see cref="RaiseMaxRelativeValue"/>;
    /// missing values, e.g. of rows stored before issue #57, never count against the round.
    /// </summary>
    public static bool IsWithinReference(ScoreEntry score)
    {
        ArgumentNullException.ThrowIfNull(score);
        return new[] { score.RelativeMoves, score.RelativeTime, score.RelativeDeviation }
            .All(value => value is not { } ratio || ratio <= RaiseMaxRelativeValue);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<CognitiveDimension, double>> GetDimensionScoresAsync(CancellationToken cancellationToken = default)
    {
        var fromUtc = _timeProvider.GetUtcNow().UtcDateTime - RunningScoreWindow;
        var scores = await _scores.GetScoresAsync(fromUtc).ConfigureAwait(false);
        return scores
            .GroupBy(s => s.CognitiveDimension)
            .ToDictionary(g => g.Key, g => RunningScore(g.OrderBy(s => s.RecordedAtUtc).Select(s => s.ScoreValue)));
    }

    /// <summary>
    /// Gets the running score of scores in chronological order: an exponential moving average, so recent rounds weigh
    /// more without a single round dominating.
    /// </summary>
    public static double RunningScore(IEnumerable<double> chronologicalScores)
    {
        ArgumentNullException.ThrowIfNull(chronologicalScores);
        double? running = null;
        foreach (var score in chronologicalScores)
        {
            running = running is { } value ? value + (RunningScoreWeight * (score - value)) : score;
        }

        return Math.Round(running ?? NeutralScore, 1);
    }

    /// <inheritdoc />
    public async Task<QuizType> ChooseQuizTypeAsync(IReadOnlyList<QuizType> available, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(available);
        if (available.Count == 0)
        {
            throw new ArgumentException("At least one game is needed.", nameof(available));
        }

        if (available.Count == 1)
        {
            return available[0];
        }

        // Weaker dimensions weigh more: a score of 20 is offered about three times as often as one of 80. A game training
        // two dimensions counts with their mean.
        var dimensions = await GetDimensionScoresAsync(cancellationToken).ConfigureAwait(false);
        var weights = available
            .Select(type => 110 - QuizCatalog.Get(type).Dimensions.Average(d => dimensions.GetValueOrDefault(d, NeutralScore)))
            .ToArray();
        var pick = _random.NextDouble() * weights.Sum();
        for (var i = 0; i < available.Count; i++)
        {
            pick -= weights[i];
            if (pick < 0)
            {
                return available[i];
            }
        }

        return available[^1];
    }
}
