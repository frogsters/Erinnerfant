namespace Erinnerfant.Models.Quiz;

/// <summary>
/// A point on the square drawing area of "Malstunde" (issue #48), relative to its side: (0, 0) is the top left and
/// (1, 1) the bottom right corner, so templates and strokes do not depend on the screen size.
/// </summary>
/// <param name="X">The horizontal position, from 0 to 1.</param>
/// <param name="Y">The vertical position, from 0 to 1.</param>
public readonly record struct DrawingPoint(double X, double Y)
{
    /// <summary>Gets the distance to <paramref name="other"/>.</summary>
    public double DistanceTo(DrawingPoint other)
    {
        var dx = X - other.X;
        var dy = Y - other.Y;
        return Math.Sqrt((dx * dx) + (dy * dy));
    }

    /// <summary>Gets the point clamped into the drawing area.</summary>
    public DrawingPoint Clamped() => new(Math.Clamp(X, 0, 1), Math.Clamp(Y, 0, 1));
}
