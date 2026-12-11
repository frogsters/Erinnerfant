using System.Globalization;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Controls;

/// <summary>
/// A light line chart of the admin dashboard (issue #32): a smooth curve with a soft area, a value axis with three
/// guides and the labels of the first, middle and last point. Colors come from the theme, including high contrast.
/// </summary>
public sealed class MetricLineChartView : GraphicsView
{
    /// <summary>Identifies the <see cref="Points"/> property.</summary>
    public static readonly BindableProperty PointsProperty =
        BindableProperty.Create(nameof(Points), typeof(IReadOnlyList<AdminDashboardChartPoint>), typeof(MetricLineChartView), null, propertyChanged: Redraw);

    /// <summary>Identifies the <see cref="LineColor"/> property.</summary>
    public static readonly BindableProperty LineColorProperty = ColorProperty(nameof(LineColor));

    /// <summary>Identifies the <see cref="AxisColor"/> property.</summary>
    public static readonly BindableProperty AxisColorProperty = ColorProperty(nameof(AxisColor));

    /// <summary>Identifies the <see cref="TextColor"/> property.</summary>
    public static readonly BindableProperty TextColorProperty = ColorProperty(nameof(TextColor));

    /// <summary>
    /// Initializes a new instance of the <see cref="MetricLineChartView"/> class.
    /// </summary>
    public MetricLineChartView()
    {
        Drawable = new ChartDrawable(this);
    }

    /// <summary>Gets or sets the points, oldest first.</summary>
    public IReadOnlyList<AdminDashboardChartPoint>? Points
    {
        get => (IReadOnlyList<AdminDashboardChartPoint>?)GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    /// <summary>Gets or sets the color of the curve.</summary>
    public Color LineColor
    {
        get => (Color)GetValue(LineColorProperty);
        set => SetValue(LineColorProperty, value);
    }

    /// <summary>Gets or sets the color of the axis and guides.</summary>
    public Color AxisColor
    {
        get => (Color)GetValue(AxisColorProperty);
        set => SetValue(AxisColorProperty, value);
    }

    /// <summary>Gets or sets the color of the labels.</summary>
    public Color TextColor
    {
        get => (Color)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }

    private static BindableProperty ColorProperty(string name) =>
        BindableProperty.Create(name, typeof(Color), typeof(MetricLineChartView), Colors.Gray, propertyChanged: Redraw);

    private static void Redraw(BindableObject bindable, object oldValue, object newValue) => ((MetricLineChartView)bindable).Invalidate();

    private sealed class ChartDrawable(MetricLineChartView view) : IDrawable
    {
        private const float LeftAxis = 40;
        private const float BottomAxis = 24;
        private const float TopPadding = 10;
        private const float FontSize = 12;

        public void Draw(ICanvas canvas, RectF bounds)
        {
            var points = view.Points;
            if (points is null || points.Count == 0)
            {
                return;
            }

            var plot = new RectF(bounds.Left + LeftAxis, bounds.Top + TopPadding, bounds.Width - LeftAxis - 8, bounds.Height - TopPadding - BottomAxis);
            var max = NiceMaximum(points.Max(p => p.Value));

            canvas.FontColor = view.TextColor;
            canvas.FontSize = FontSize;
            canvas.StrokeColor = view.AxisColor;
            canvas.StrokeSize = 1;
            foreach (var share in new[] { 0f, 0.5f, 1f })
            {
                var y = plot.Bottom - (plot.Height * share);
                canvas.DrawLine(plot.Left, y, plot.Right, y);
                canvas.DrawString((max * share).ToString("0.#", CultureInfo.CurrentCulture), bounds.Left, y - 8, LeftAxis - 6, 16, HorizontalAlignment.Right, VerticalAlignment.Center);
            }

            var positions = points
                .Select((p, i) => new PointF(
                    points.Count == 1 ? plot.Center.X : plot.Left + (plot.Width * i / (points.Count - 1)),
                    plot.Bottom - (float)(plot.Height * (p.Value / max))))
                .ToList();

            var line = Smooth(positions);
            var area = Smooth(positions);
            area.LineTo(positions[^1].X, plot.Bottom);
            area.LineTo(positions[0].X, plot.Bottom);
            area.Close();
            canvas.FillColor = view.LineColor.WithAlpha(0.15f);
            canvas.FillPath(area);

            canvas.StrokeColor = view.LineColor;
            canvas.StrokeSize = 3;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeLineJoin = LineJoin.Round;
            canvas.DrawPath(line);

            if (points.Count <= 31)
            {
                canvas.FillColor = view.LineColor;
                foreach (var position in positions)
                {
                    canvas.FillCircle(position, 3);
                }
            }

            foreach (var index in new[] { 0, points.Count / 2, points.Count - 1 }.Distinct())
            {
                var alignment = index == 0 ? HorizontalAlignment.Left : index == points.Count - 1 ? HorizontalAlignment.Right : HorizontalAlignment.Center;
                var x = alignment switch
                {
                    HorizontalAlignment.Left => positions[index].X - 4,
                    HorizontalAlignment.Right => positions[index].X - 76,
                    _ => positions[index].X - 40
                };
                canvas.DrawString(points[index].Label, x, plot.Bottom + 4, 80, BottomAxis - 4, alignment, VerticalAlignment.Top);
            }
        }

        /// <summary>Rounds the largest value up to 1, 2 or 5 times a power of ten, so the guides get even labels.</summary>
        private static double NiceMaximum(double value)
        {
            if (value <= 0)
            {
                return 1;
            }

            var magnitude = Math.Pow(10, Math.Floor(Math.Log10(value)));
            var step = value / magnitude;
            return (step <= 1 ? 1 : step <= 2 ? 2 : step <= 5 ? 5 : 10) * magnitude;
        }

        /// <summary>Connects the points with gentle curves through their midpoints.</summary>
        private static PathF Smooth(IReadOnlyList<PointF> positions)
        {
            var path = new PathF();
            path.MoveTo(positions[0]);
            for (var i = 1; i < positions.Count; i++)
            {
                var previous = positions[i - 1];
                var current = positions[i];
                var midX = (previous.X + current.X) / 2;
                path.CurveTo(midX, previous.Y, midX, current.Y, current.X, current.Y);
            }

            return path;
        }
    }
}
