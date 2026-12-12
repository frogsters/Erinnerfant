using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>How well one element of the template was drawn.</summary>
/// <param name="Part">The element.</param>
/// <param name="Coverage">The share of the element traced, from 0 to 1.</param>
/// <param name="IsComplete">Whether the element counts as drawn.</param>
public sealed record DrawingPartResult(DrawingPart Part, double Coverage, bool IsComplete);

/// <summary>The geometric check of a drawing against its template (issue #48).</summary>
/// <param name="Parts">The result per element, in template order.</param>
/// <param name="Coverage">The mean coverage of all elements, from 0 to 1.</param>
/// <param name="Precision">The share of the drawn line near the template, from 0 to 1; 0 without a drawing.</param>
/// <param name="MeanDeviation">The mean distance of the drawn line from the template, relative to the side of the area.</param>
/// <param name="Tremor">The mean jitter of the drawn line around its smoothed course, relative to the side of the area.</param>
/// <param name="LengthRatio">The length of the drawn line divided by the length of the template; far above 1 for scribbles.</param>
/// <param name="StrokeCount">The number of strokes.</param>
/// <param name="PointCount">The number of evenly spaced points of the drawn line.</param>
public sealed record DrawingEvaluation(
    IReadOnlyList<DrawingPartResult> Parts,
    double Coverage,
    double Precision,
    double MeanDeviation,
    double Tremor,
    double LengthRatio,
    int StrokeCount,
    int PointCount)
{
    /// <summary>Gets the number of elements drawn completely.</summary>
    public int CompletedParts => Parts.Count(p => p.IsComplete);

    /// <summary>Gets a value indicating whether nothing was drawn.</summary>
    public bool IsEmpty => PointCount == 0;
}
