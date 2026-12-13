using Erinnerfant.Data;
using Erinnerfant.Models.Quiz;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Default <see cref="IScoringEngine"/> on the local score history.
/// </summary>
/// <remarks>
/// Before a round is written, the level the <see cref="IAdaptiveEngine"/> recommends from the history so far is read: a
/// round on any other level was chosen by hand and is marked with <see cref="ScoreEntry.IsManualLevel"/>, so the
/// adaptive engine can damp it (issue #57). The round's figures relative to the level's reference values are stored too.
/// </remarks>
public sealed class ScoringEngine : IScoringEngine
{
    /// <summary>
    /// Rounds finished faster than this are implausible, e.g. a slip of the finger on an already solved restore; they are
    /// stored for audit but excluded from scoring by the soft flag.
    /// </summary>
    public static readonly TimeSpan MinimumPlausibleDuration = TimeSpan.FromSeconds(3);

    private readonly IScoreRepository _scores;
    private readonly IQuizHighScoreRepository _highScores;
    private readonly IAdaptiveEngine _adaptive;
    private readonly TimeProvider _timeProvider;
    private readonly IPlayerAgeProvider? _ages;
    private readonly ILogger<ScoringEngine> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ScoringEngine"/> class.
    /// </summary>
    public ScoringEngine(
        IScoreRepository scores,
        IQuizHighScoreRepository highScores,
        IAdaptiveEngine adaptive,
        TimeProvider timeProvider,
        ILogger<ScoringEngine> logger,
        IPlayerAgeProvider? ages = null)
    {
        _ages = ages;
        _scores = scores;
        _highScores = highScores;
        _adaptive = adaptive;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>Reads the age stored with the round; a failure leaves it unknown instead of losing the round.</summary>
    private async Task<int?> ReadAgeAsync()
    {
        if (_ages is null)
        {
            return null;
        }

        try
        {
            return await _ages.GetPrimaryUserAgeAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading the player age failed; the round is stored without it.");
            return null;
        }
    }

    /// <summary>Gets a value indicating whether a round counts for the scoring, see <see cref="MinimumPlausibleDuration"/>.</summary>
    public static bool IsPlausible(QuizRoundResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return !result.IsCompleted || result.Duration >= MinimumPlausibleDuration;
    }

    /// <inheritdoc />
    public async Task<QuizRoundOutcome> RecordRoundAsync(QuizRoundResult result, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(result);
        var value = result.Score.ScoreValue;
        if (result.Player != PlayerKind.MainUser)
        {
            return new QuizRoundOutcome(value, IsRecorded: false, IsNewPersonalBest: false, PersonalBest: null);
        }

        var definition = QuizCatalog.Get(result.QuizType);
        var (nowUtc, hour) = Now();
        var isPlausible = IsPlausible(result);
        var recommendedLevel = await GetRecommendedLevelAsync(result.QuizType, cancellationToken).ConfigureAwait(false);
        var relative = result.Score.Relative;
        var entry = new ScoreEntry
        {
            Id = Guid.NewGuid(),
            ScoreValue = value,
            CognitiveDimension = definition.Dimension,
            SourceType = ScoreSourceType.Quiz,
            QuizType = result.QuizType,
            DifficultyLevel = result.DifficultyLevel,
            RecordedAtUtc = nowUtc,
            LocalHourOfDay = hour,
            Accuracy = result.Score.Accuracy,
            DurationSeconds = Math.Round(result.Duration.TotalSeconds, 1),
            Moves = result.Moves,
            IsCompleted = result.IsCompleted,
            PlayerAgeYears = await ReadAgeAsync().ConfigureAwait(false),
            IsManualLevel = recommendedLevel is { } recommended && recommended != result.DifficultyLevel,
            RecommendedLevel = recommendedLevel,
            RelativeMoves = relative?.Moves,
            RelativeTime = relative?.Time,
            RelativeDeviation = relative?.Deviation,
            IsExcludedFromScoring = !isPlausible
        };
        await _scores.AddScoreAsync(entry).ConfigureAwait(false);
        if (!isPlausible)
        {
            _logger.LogWarning("An implausibly fast round of {QuizType} was excluded from scoring", result.QuizType);
        }

        var best = await _highScores.GetAsync(result.QuizType).ConfigureAwait(false);
        if (!result.IsCompleted || !isPlausible)
        {
            return new QuizRoundOutcome(value, IsRecorded: true, IsNewPersonalBest: false, best);
        }

        var isNewBest = best is null || value > best.BestScore;
        var updated = isNewBest
            ? new QuizHighScore
            {
                QuizType = result.QuizType,
                BestScore = value,
                DifficultyLevel = result.DifficultyLevel,
                DurationSeconds = entry.DurationSeconds,
                AchievedAtUtc = nowUtc,
                HighestLevelCompleted = Math.Max(best?.HighestLevelCompleted ?? 0, result.DifficultyLevel)
            }
            : best!;
        if (!isNewBest)
        {
            updated.HighestLevelCompleted = Math.Max(updated.HighestLevelCompleted, result.DifficultyLevel);
        }

        await _highScores.SaveAsync(updated).ConfigureAwait(false);
        return new QuizRoundOutcome(value, IsRecorded: true, isNewBest, updated);
    }

    /// <inheritdoc />
    public async Task<bool> RecordAbortAsync(QuizAbort abort, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(abort);
        if (abort.Player != PlayerKind.MainUser)
        {
            return false;
        }

        var (nowUtc, hour) = Now();
        await _scores.AddAbortAsync(new GameAbortEntry
        {
            Id = Guid.NewGuid(),
            QuizType = abort.QuizType,
            RecordedAtUtc = nowUtc,
            LocalHourOfDay = hour,
            DifficultyLevel = abort.DifficultyLevel,
            AbortReason = abort.Reason,
            Trigger = abort.Trigger
        }).ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    public Task<QuizHighScore?> GetPersonalBestAsync(QuizType quizType, CancellationToken cancellationToken = default) =>
        _highScores.GetAsync(quizType);

    /// <summary>
    /// Gets the level recommended for the round from the history before it, or <c>null</c> if it cannot be read; the
    /// round is then stored unmarked rather than lost.
    /// </summary>
    private async Task<int?> GetRecommendedLevelAsync(QuizType quizType, CancellationToken cancellationToken)
    {
        try
        {
            var recommendation = await _adaptive.RecommendAsync(quizType, cancellationToken).ConfigureAwait(false);
            return recommendation.Level;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "The recommended level of {QuizType} could not be read; the round is stored without it", quizType);
            return null;
        }
    }

    private (DateTime NowUtc, int LocalHour) Now()
    {
        var now = _timeProvider.GetUtcNow();
        return (now.UtcDateTime, TimeZoneInfo.ConvertTime(now, _timeProvider.LocalTimeZone).Hour);
    }
}
