using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Checks a drawing geometrically against its template (issue #48) instead of pixel by pixel: every element is sampled
/// evenly and counts as traced where a stroke passes within the level's generous tolerance, so shaky lines still hit.
/// Small elements such as windows get a tighter tolerance, so a single dot in their middle does not fill them. Free of
/// MAUI types and deterministic.
/// </summary>
public static class DrawingEvaluator
{
    /// <summary>The spacing of the sample points on the template.</summary>
    public const double GuideSpacing = 0.015;

    /// <summary>The spacing of the sample points on the drawn line.</summary>
    public const double StrokeSpacing = 0.01;

    /// <summary>How much farther than the tolerance a drawn point may lie and still count as near the template.</summary>
    public const double PrecisionFactor = 1.5;

    /// <summary>The tolerance of a line is at most this share of its own extent.</summary>
    public const double SmallPathFactor = 0.3;

    /// <summary>The smallest tolerance of any line.</summary>
    public const double MinTolerance = 0.045;

    private const int SmoothingRadius = 3;

    /// <summary>Evaluates the strokes of a round.</summary>
    /// <param name="round">The round with level and template.</param>
    /// <param name="strokes">The strokes in area coordinates.</param>
    public static DrawingEvaluation Evaluate(DrawingRound round, IReadOnlyList<IReadOnlyList<DrawingPoint>> strokes)
    {
        ArgumentNullException.ThrowIfNull(round);
        ArgumentNullException.ThrowIfNull(strokes);
        var level = round.Level;
        var drawnStrokes = strokes.Where(s => s.Count > 0).Select(s => Resample(s, StrokeSpacing)).ToList();
        var drawn = drawnStrokes.SelectMany(s => s).ToList();

        var parts = new List<DrawingPartResult>(round.Template.Parts.Count);
        var guide = new List<DrawingPoint>();
        foreach (var part in round.Template.Parts)
        {
            var samples = 0;
            var hits = 0;
            foreach (var path in part.Paths)
            {
                var tolerance = ToleranceFor(path, level.Tolerance);
                foreach (var point in Resample(path, GuideSpacing))
                {
                    guide.Add(point);
                    samples++;
                    if (NearestDistance(point, drawn) <= tolerance)
                    {
                        hits++;
                    }
                }
            }

            var coverage = samples == 0 ? 0 : (double)hits / samples;
            parts.Add(new DrawingPartResult(part.Part, coverage, coverage >= level.CompletionThreshold));
        }

        var deviations = drawn.Select(p => NearestDistance(p, guide)).ToList();
        var drawnLength = drawnStrokes.Sum(Length);
        var guideLength = round.Template.Parts.SelectMany(p => p.Paths).Sum(Length);
        var precisionLimit = level.Tolerance * PrecisionFactor;
        return new DrawingEvaluation(
            parts,
            parts.Count == 0 ? 0 : parts.Average(p => p.Coverage),
            drawn.Count == 0 ? 0 : (double)deviations.Count(d => d <= precisionLimit) / drawn.Count,
            deviations.Count == 0 ? 0 : deviations.Average(),
            Tremor(drawnStrokes),
            guideLength <= 0 ? 0 : drawnLength / guideLength,
            strokes.Count(s => s.Count > 0),
            drawn.Count);
    }

    /// <summary>Returns points every <paramref name="spacing"/> along a line, including its first and last point.</summary>
    /// <param name="path">The line.</param>
    /// <param name="spacing">The distance between two points.</param>
    public static IReadOnlyList<DrawingPoint> Resample(IReadOnlyList<DrawingPoint> path, double spacing)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(spacing);
        if (path.Count == 0)
        {
            return [];
        }

        var result = new List<DrawingPoint> { path[0] };
        var carried = 0.0;
        for (var i = 1; i < path.Count; i++)
        {
            var from = path[i - 1];
            var to = path[i];
            var length = from.DistanceTo(to);
            var position = spacing - carried;
            while (position <= length + 1e-9)
            {
                var t = position / length;
                result.Add(new DrawingPoint(from.X + ((to.X - from.X) * t), from.Y + ((to.Y - from.Y) * t)));
                position += spacing;
            }

            carried = length - (position - spacing);
        }

        if (result[^1].DistanceTo(path[^1]) > 1e-9)
        {
            result.Add(path[^1]);
        }

        return result;
    }

    private static double Length(IReadOnlyList<DrawingPoint> path)
    {
        var length = 0.0;
        for (var i = 1; i < path.Count; i++)
        {
            length += path[i - 1].DistanceTo(path[i]);
        }

        return length;
    }

    private static double ToleranceFor(IReadOnlyList<DrawingPoint> path, double levelTolerance)
    {
        var extent = Math.Max(path.Max(p => p.X) - path.Min(p => p.X), path.Max(p => p.Y) - path.Min(p => p.Y));
        return Math.Clamp(extent * SmallPathFactor, MinTolerance, levelTolerance);
    }

    private static double NearestDistance(DrawingPoint point, List<DrawingPoint> others)
    {
        var best = double.MaxValue;
        foreach (var other in others)
        {
            var dx = point.X - other.X;
            var dy = point.Y - other.Y;
            var squared = (dx * dx) + (dy * dy);
            if (squared < best)
            {
                best = squared;
            }
        }

        return others.Count == 0 ? double.MaxValue : Math.Sqrt(best);
    }

    private static double Tremor(List<IReadOnlyList<DrawingPoint>> strokes)
    {
        var total = 0.0;
        var count = 0;
        foreach (var stroke in strokes.Where(s => s.Count > (2 * SmoothingRadius) + 1))
        {
            for (var i = SmoothingRadius; i < stroke.Count - SmoothingRadius; i++)
            {
                double x = 0, y = 0;
                for (var j = i - SmoothingRadius; j <= i + SmoothingRadius; j++)
                {
                    x += stroke[j].X;
                    y += stroke[j].Y;
                }

                var window = (2 * SmoothingRadius) + 1;
                total += stroke[i].DistanceTo(new DrawingPoint(x / window, y / window));
                count++;
            }
        }

        return count == 0 ? 0 : total / count;
    }
}
