using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The strokes drawn on the "Malstunde" area (issue #48), shared by the drawing view, which feeds the finger positions,
/// and the view model, which checks them. Points closer than <see cref="MinPointDistance"/> are skipped, so a resting
/// finger does not pile up points; all points are clamped into the area.
/// </summary>
public sealed class DrawingSketch
{
    /// <summary>The smallest distance between two recorded points of a stroke.</summary>
    public const double MinPointDistance = 0.004;

    private readonly List<List<DrawingPoint>> _strokes = [];
    private List<DrawingPoint>? _current;

    /// <summary>Raised whenever a point is added or the strokes are cleared, e.g. to redraw.</summary>
    public event EventHandler? Changed;

    /// <summary>Raised when a stroke ends or the strokes are cleared.</summary>
    public event EventHandler? StrokeCompleted;

    /// <summary>Gets or sets a value indicating whether new strokes are taken.</summary>
    public bool IsEnabled { get; set; }

    /// <summary>Gets the strokes in drawing order.</summary>
    public IReadOnlyList<IReadOnlyList<DrawingPoint>> Strokes => _strokes;

    /// <summary>Gets a value indicating whether nothing is drawn.</summary>
    public bool IsEmpty => _strokes.Count == 0;

    /// <summary>Starts a stroke; ignored while drawing is disabled.</summary>
    /// <param name="point">The first point.</param>
    public void BeginStroke(DrawingPoint point)
    {
        if (!IsEnabled)
        {
            return;
        }

        _current = [point.Clamped()];
        _strokes.Add(_current);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Continues the running stroke.</summary>
    /// <param name="point">The next point.</param>
    public void ContinueStroke(DrawingPoint point)
    {
        if (_current is null || !IsEnabled)
        {
            return;
        }

        var clamped = point.Clamped();
        if (clamped.DistanceTo(_current[^1]) < MinPointDistance)
        {
            return;
        }

        _current.Add(clamped);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Ends the running stroke.</summary>
    public void EndStroke()
    {
        if (_current is null)
        {
            return;
        }

        _current = null;
        StrokeCompleted?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Removes all strokes.</summary>
    public void Clear()
    {
        _current = null;
        _strokes.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
        StrokeCompleted?.Invoke(this, EventArgs.Empty);
    }
}
