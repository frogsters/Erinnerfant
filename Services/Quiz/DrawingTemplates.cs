using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The fixed geometry of the "Malstunde" figures (issue #48) on the square drawing area with a calm margin; built once,
/// never at random.
/// </summary>
public static class DrawingTemplates
{
    private static readonly Dictionary<DrawingFigure, DrawingTemplate> All = Enum.GetValues<DrawingFigure>().ToDictionary(f => f, Build);

    /// <summary>Gets the template of a figure.</summary>
    /// <param name="figure">The figure.</param>
    public static DrawingTemplate For(DrawingFigure figure) =>
        All.TryGetValue(figure, out var template) ? template : throw new ArgumentOutOfRangeException(nameof(figure), figure, "Unknown figure.");

    private static DrawingTemplate Build(DrawingFigure figure) => figure switch
    {
        DrawingFigure.Circle => Single(figure, Circle(0.5, 0.5, 0.35)),
        DrawingFigure.Square => Single(figure, Rectangle(0.18, 0.18, 0.82, 0.82)),
        DrawingFigure.Triangle => Single(figure, Closed((0.5, 0.15), (0.85, 0.82), (0.15, 0.82))),
        DrawingFigure.Heart => Single(figure, Heart()),
        DrawingFigure.House => new(figure,
        [
            Part(DrawingPart.Wall, Rectangle(0.22, 0.45, 0.78, 0.85)),
            Part(DrawingPart.Roof, Open((0.15, 0.47), (0.5, 0.15), (0.85, 0.47)))
        ]),
        DrawingFigure.Sun => new(figure,
        [
            Part(DrawingPart.SunDisc, Circle(0.5, 0.5, 0.2)),
            new DrawingTemplatePart(DrawingPart.Rays, Enumerable.Range(0, 8).Select(i => Ray(i * Math.PI / 4)).ToList())
        ]),
        DrawingFigure.DetailedHouse => new(figure,
        [
            Part(DrawingPart.Wall, Rectangle(0.2, 0.45, 0.8, 0.88)),
            Part(DrawingPart.Roof, Open((0.13, 0.47), (0.5, 0.13), (0.87, 0.47))),
            Part(DrawingPart.LeftWindow, Rectangle(0.27, 0.52, 0.41, 0.64)),
            Part(DrawingPart.RightWindow, Rectangle(0.59, 0.52, 0.73, 0.64)),
            Part(DrawingPart.Door, Open((0.43, 0.88), (0.43, 0.7), (0.57, 0.7), (0.57, 0.88)))
        ]),
        DrawingFigure.Flower => new(figure,
        [
            new DrawingTemplatePart(DrawingPart.Petals, Enumerable.Range(0, 6)
                .Select(i => Circle(0.5 + (0.14 * Math.Cos(i * Math.PI / 3)), 0.33 + (0.14 * Math.Sin(i * Math.PI / 3)), 0.07)).ToList()),
            Part(DrawingPart.FlowerCenter, Circle(0.5, 0.33, 0.07)),
            Part(DrawingPart.Stem, Open((0.5, 0.47), (0.5, 0.88))),
            Part(DrawingPart.Leaf, Closed((0.5, 0.72), (0.58, 0.64), (0.68, 0.59), (0.76, 0.58), (0.7, 0.66), (0.6, 0.71)))
        ]),
        DrawingFigure.Tree => new(figure,
        [
            Part(DrawingPart.Crown, Circle(0.5, 0.35, 0.26)),
            Part(DrawingPart.Trunk, Open((0.43, 0.6), (0.43, 0.9), (0.57, 0.9), (0.57, 0.6))),
            new DrawingTemplatePart(DrawingPart.Branches,
            [
                Open((0.5, 0.58), (0.5, 0.4)),
                Open((0.5, 0.5), (0.37, 0.37)),
                Open((0.5, 0.46), (0.63, 0.33))
            ])
        ]),
        _ => throw new ArgumentOutOfRangeException(nameof(figure), figure, "Unknown figure.")
    };

    private static DrawingTemplate Single(DrawingFigure figure, IReadOnlyList<DrawingPoint> path) =>
        new(figure, [Part(DrawingPart.Outline, path)]);

    private static DrawingTemplatePart Part(DrawingPart part, IReadOnlyList<DrawingPoint> path) => new(part, [path]);

    private static DrawingPoint[] Circle(double centerX, double centerY, double radius, int segments = 48) =>
        Enumerable.Range(0, segments + 1)
            .Select(i => new DrawingPoint(centerX + (radius * Math.Cos(2 * Math.PI * i / segments)), centerY + (radius * Math.Sin(2 * Math.PI * i / segments))))
            .ToArray();

    private static DrawingPoint[] Rectangle(double left, double top, double right, double bottom) =>
        Closed((left, top), (right, top), (right, bottom), (left, bottom));

    private static DrawingPoint[] Ray(double angle) =>
        Open((0.5 + (0.27 * Math.Cos(angle)), 0.5 + (0.27 * Math.Sin(angle))), (0.5 + (0.42 * Math.Cos(angle)), 0.5 + (0.42 * Math.Sin(angle))));

    private static DrawingPoint[] Heart(int segments = 64) =>
        Enumerable.Range(0, segments + 1).Select(i =>
        {
            var t = 2 * Math.PI * i / segments;
            var x = 16 * Math.Pow(Math.Sin(t), 3);
            var y = (13 * Math.Cos(t)) - (5 * Math.Cos(2 * t)) - (2 * Math.Cos(3 * t)) - Math.Cos(4 * t);
            return new DrawingPoint(0.5 + (x * 0.021), 0.47 - (y * 0.021));
        }).ToArray();

    private static DrawingPoint[] Open(params (double X, double Y)[] points) => points.Select(p => new DrawingPoint(p.X, p.Y)).ToArray();

    private static DrawingPoint[] Closed(params (double X, double Y)[] points) => Open([.. points, points[0]]);
}
