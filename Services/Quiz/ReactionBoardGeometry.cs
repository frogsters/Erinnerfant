namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The geometry of the "Blitzschnell" board (issue #47), shared by drawing and hit testing: a field of a relative size at
/// a relative position always lies completely on the board, and taps slightly beside it still count.
/// </summary>
public static class ReactionBoardGeometry
{
    /// <summary>Taps up to this factor of the radius away from the center still hit, for less precise fingers.</summary>
    public const double TapTolerance = 1.2;

    /// <summary>Gets the center and radius of a field on the board.</summary>
    /// <param name="width">The board width.</param>
    /// <param name="height">The board height.</param>
    /// <param name="x">The horizontal position from 0 to 1 across the free space.</param>
    /// <param name="y">The vertical position from 0 to 1 across the free space.</param>
    /// <param name="size">The diameter as a share of the shorter side.</param>
    public static (double CenterX, double CenterY, double Radius) Place(double width, double height, double x, double y, double size)
    {
        var diameter = Math.Clamp(size, 0, 1) * Math.Max(0, Math.Min(width, height));
        var radius = diameter / 2;
        return (radius + (Math.Clamp(x, 0, 1) * (width - diameter)), radius + (Math.Clamp(y, 0, 1) * (height - diameter)), radius);
    }

    /// <summary>Gets whether a tap at a point of the board hits the field.</summary>
    public static bool Hits(double width, double height, double x, double y, double size, double tapX, double tapY)
    {
        var (centerX, centerY, radius) = Place(width, height, x, y, size);
        var dx = tapX - centerX;
        var dy = tapY - centerY;
        return radius > 0 && Math.Sqrt((dx * dx) + (dy * dy)) <= radius * TapTolerance;
    }
}
