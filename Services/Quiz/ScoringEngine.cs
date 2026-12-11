using Erinnerfant.Data;
using Erinnerfant.Models.Quiz;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Default <see cref="IScoringEngine"/> on the local score history.
/// </summary>
public sealed class ScoringEngine : IScoringEngine
{
    /// <summary>
    /// Rounds finished faster than this are implausible, e.g. a slip of the finger on an already solved restore; they are
    /// stored for audit but excluded from scoring by the soft flag.
    /// </summary>
    public static readonly TimeSpan MinimumPlausibleDuration = TimeSpan.FromSeconds(3);

    private readonly IScoreRepository _scores;
    private readonly IQuizHighScoreRepository _highScores;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ScoringEngine> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ScoringEngine"/> class.
    /// </summary>
    public ScoringEngine(IScoreRepository scores, IQuizHighScoreRepository highScores, TimeProvider timeProvider, ILogger<ScoringEngine> logger)
    {
        _scores = scores;
        _highScores = highScores;
        _timeProvider = timeProvider;
        _logger = logger;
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

    private (DateTime NowUtc, int LocalHour) Now()
    {
        var now = _timeProvider.GetUtcNow();
        return (now.UtcDateTime, TimeZoneInfo.ConvertTime(now, _timeProvider.LocalTimeZone).Hour);
    }
}
