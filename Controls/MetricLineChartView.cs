using System.Globalization;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Controls;

/// <summary>
/// A light line chart of the admin dashboard (issue #32): smooth curves, a value axis with three guides and the labels of
/// the first, middle and last point. Since issue #84 several curves can be overlaid, each in the theme color named by its
/// <see cref="MetricChartSeries.ColorKey"/>, and a point without data leaves a gap in its curve. A single curve keeps its
/// soft area.
/// </summary>
public sealed class MetricLineChartView : GraphicsView
{
    /// <summary>Identifies the <see cref="Points"/> property.</summary>
    public static readonly BindableProperty PointsProperty =
        BindableProperty.Create(nameof(Points), typeof(IReadOnlyList<AdminDashboardChartPoint>), typeof(MetricLineChartView), null, propertyChanged: Redraw);

    /// <summary>Identifies the <see cref="Series"/> property.</summary>
    public static readonly BindableProperty SeriesProperty =
        BindableProperty.Create(nameof(Series), typeof(IReadOnlyList<MetricChartSeries>), typeof(MetricLineChartView), null, propertyChanged: Redraw);

    /// <summary>Identifies the <see cref="Maximum"/> property.</summary>
    public static readonly BindableProperty MaximumProperty =
        BindableProperty.Create(nameof(Maximum), typeof(double?), typeof(MetricLineChartView), null, propertyChanged: Redraw);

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

    /// <summary>Gets or sets the curves to overlay; when set, <see cref="Points"/> only supplies the labels.</summary>
    public IReadOnlyList<MetricChartSeries>? Series
    {
        get => (IReadOnlyList<MetricChartSeries>?)GetValue(SeriesProperty);
        set => SetValue(SeriesProperty, value);
    }

    /// <summary>Gets or sets the top of the value axis, or <c>null</c> to round the largest value up.</summary>
    public double? Maximum
    {
        get => (double?)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>Gets or sets the points, oldest first: the labels, and the curve when no <see cref="Series"/> is set.</summary>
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

            var series = view.Series is { Count: > 0 } overlaid
                ? overlaid.Select(c => (Color: Resolve(c.ColorKey), c.Values)).ToList()
                : [(view.LineColor, (IReadOnlyList<double?>)points.Select(p => p.Value).ToList())];
            var plot = new RectF(bounds.Left + LeftAxis, bounds.Top + TopPadding, bounds.Width - LeftAxis - 8, bounds.Height - TopPadding - BottomAxis);
            var known = series.SelectMany(c => c.Values).OfType<double>().ToList();
            var max = view.Maximum ?? NiceMaximum(known.Count == 0 ? 0 : known.Max());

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

            float X(int index) => points.Count == 1 ? plot.Center.X : plot.Left + (plot.Width * index / (points.Count - 1));
            foreach (var (color, values) in series)
            {
                var positions = values
                    .Select((v, i) => v is { } value && i < points.Count ? new PointF(X(i), plot.Bottom - (float)(plot.Height * Math.Min(value, max) / max)) : (PointF?)null)
                    .ToList();
                foreach (var segment in Segments(positions))
                {
                    if (series.Count == 1 && segment.Count > 1)
                    {
                        var area = Smooth(segment);
                        area.LineTo(segment[^1].X, plot.Bottom);
                        area.LineTo(segment[0].X, plot.Bottom);
                        area.Close();
                        canvas.FillColor = color.WithAlpha(0.15f);
                        canvas.FillPath(area);
                    }

                    canvas.StrokeColor = color;
                    canvas.StrokeSize = 3;
                    canvas.StrokeLineCap = LineCap.Round;
                    canvas.StrokeLineJoin = LineJoin.Round;
                    canvas.DrawPath(Smooth(segment));
                    if (points.Count <= 31 || segment.Count == 1)
                    {
                        canvas.FillColor = color;
                        foreach (var position in segment)
                        {
                            canvas.FillCircle(position, 3);
                        }
                    }
                }
            }

            foreach (var index in new[] { 0, points.Count / 2, points.Count - 1 }.Distinct())
            {
                var alignment = index == 0 ? HorizontalAlignment.Left : index == points.Count - 1 ? HorizontalAlignment.Right : HorizontalAlignment.Center;
                var x = alignment switch
                {
                    HorizontalAlignment.Left => X(index) - 4,
                    HorizontalAlignment.Right => X(index) - 76,
                    _ => X(index) - 40
                };
                canvas.DrawString(points[index].Label, x, plot.Bottom + 4, 80, BottomAxis - 4, alignment, VerticalAlignment.Top);
            }
        }

        /// <summary>Splits a curve at its gaps into runs of consecutive points with data.</summary>
        private static IEnumerable<List<PointF>> Segments(IEnumerable<PointF?> positions)
        {
            var run = new List<PointF>();
            foreach (var position in positions)
            {
                if (position is { } point)
                {
                    run.Add(point);
                    continue;
                }

                if (run.Count > 0)
                {
                    yield return run;
                    run = new List<PointF>();
                }
            }

            if (run.Count > 0)
            {
                yield return run;
            }
        }

        private Color Resolve(string key) =>
            Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Color color ? color : view.LineColor;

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
