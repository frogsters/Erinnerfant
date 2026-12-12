using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The quiz engine of the drawing game "Malstunde" (issues #26, #48): creates the rounds of the fixed level table,
/// checks drawings against their template and keeps the silent stroke history for the admin.
/// </summary>
public interface IDrawingGameEngine
{
    /// <summary>Creates the round of a level; every round of the same level has the same template.</summary>
    /// <param name="level">The level, from 1 to <see cref="DrawingLevelCatalog.MaxLevel"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">The level does not exist.</exception>
    DrawingRound CreateRound(int level);

    /// <summary>Checks the strokes of a round against its template.</summary>
    /// <param name="round">The round.</param>
    /// <param name="strokes">The strokes in area coordinates.</param>
    DrawingEvaluation Evaluate(DrawingRound round, IReadOnlyList<IReadOnlyList<DrawingPoint>> strokes);

    /// <summary>Stores the stroke figures of a finished round of the main user for the motor history.</summary>
    /// <param name="round">The round.</param>
    /// <param name="evaluation">The evaluated drawing.</param>
    /// <param name="duration">The drawing time.</param>
    Task RecordStrokeHistoryAsync(DrawingRound round, DrawingEvaluation evaluation, TimeSpan duration);

    /// <summary>Gets the latest stroke records, newest first.</summary>
    /// <param name="count">The most records to return.</param>
    Task<IReadOnlyList<DrawingRoundRecord>> GetStrokeHistoryAsync(int count);
}
