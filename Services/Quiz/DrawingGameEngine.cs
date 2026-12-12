using Erinnerfant.Data;
using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>Default <see cref="IDrawingGameEngine"/> on the fixed level table and the SQLite stroke history.</summary>
public sealed class DrawingGameEngine : IDrawingGameEngine
{
    private readonly IDrawingRoundRepository _rounds;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="DrawingGameEngine"/> class.
    /// </summary>
    public DrawingGameEngine(IDrawingRoundRepository rounds, TimeProvider timeProvider)
    {
        _rounds = rounds;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public DrawingRound CreateRound(int level) => DrawingRound.Create(DrawingLevelCatalog.Get(level));

    /// <inheritdoc />
    public DrawingEvaluation Evaluate(DrawingRound round, IReadOnlyList<IReadOnlyList<DrawingPoint>> strokes) =>
        DrawingEvaluator.Evaluate(round, strokes);

    /// <inheritdoc />
    public Task RecordStrokeHistoryAsync(DrawingRound round, DrawingEvaluation evaluation, TimeSpan duration)
    {
        ArgumentNullException.ThrowIfNull(round);
        ArgumentNullException.ThrowIfNull(evaluation);
        return _rounds.AddAsync(new DrawingRoundRecord
        {
            Id = Guid.NewGuid(),
            RecordedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
            DifficultyLevel = round.Level.Level,
            Figure = round.Template.Figure,
            StrokeCount = evaluation.StrokeCount,
            Coverage = evaluation.Coverage,
            Precision = evaluation.Precision,
            MeanDeviation = evaluation.MeanDeviation,
            Tremor = evaluation.Tremor,
            CompletedParts = evaluation.CompletedParts,
            PartCount = evaluation.Parts.Count,
            DurationSeconds = duration.TotalSeconds
        });
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<DrawingRoundRecord>> GetStrokeHistoryAsync(int count) => _rounds.GetRecentAsync(count);
}
