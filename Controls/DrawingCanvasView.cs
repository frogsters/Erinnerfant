using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.Controls;

/// <summary>
/// The square drawing area of "Malstunde" (issue #48): a sheet of paper with the template as a light dashed outline
/// (fainter on later levels, hidden when drawn from memory) and the player's strokes as thick, smooth, high-contrast lines.
/// Finger positions are handed to the <see cref="Sketch"/> relative to the sheet, so drawings do not depend on the screen.
/// </summary>
public sealed class DrawingCanvasView : GraphicsView, IDrawable
{
    /// <summary>Identifies the <see cref="Template"/> bindable property.</summary>
    public static readonly BindableProperty TemplateProperty =
        BindableProperty.Create(nameof(Template), typeof(DrawingTemplate), typeof(DrawingCanvasView), propertyChanged: OnVisualChanged);

    /// <summary>Identifies the <see cref="GuideMode"/> bindable property.</summary>
    public static readonly BindableProperty GuideModeProperty =
        BindableProperty.Create(nameof(GuideMode), typeof(DrawingGuideMode), typeof(DrawingCanvasView), DrawingGuideMode.Full, propertyChanged: OnVisualChanged);

    /// <summary>Identifies the <see cref="Sketch"/> bindable property.</summary>
    public static readonly BindableProperty SketchProperty =
        BindableProperty.Create(nameof(Sketch), typeof(DrawingSketch), typeof(DrawingCanvasView), propertyChanged: OnSketchChanged);

    private const float SheetPadding = 4;
    private const float StrokeWidth = 12;

    private static readonly Color PaperColor = Color.FromArgb("#FFFDF6");
    private static readonly Color PaperEdgeColor = Color.FromArgb("#B9A98E");
    private static readonly Color GuideColor = Color.FromArgb("#7FA6D6");
    private static readonly Color FaintGuideColor = Color.FromArgb("#C3D4E8");
    private static readonly Color InkColor = Color.FromArgb("#17325C");

    /// <summary>
    /// Initializes a new instance of the <see cref="DrawingCanvasView"/> class.
    /// </summary>
    public DrawingCanvasView()
    {
        Drawable = this;
        AutomationProperties.SetIsInAccessibleTree(this, true);
        StartInteraction += (_, e) => Feed(e, (sketch, point) => sketch.BeginStroke(point));
        DragInteraction += (_, e) => Feed(e, (sketch, point) => sketch.ContinueStroke(point));
        EndInteraction += (_, _) => Sketch?.EndStroke();
        CancelInteraction += (_, _) => Sketch?.EndStroke();
    }

    /// <summary>Gets or sets the template drawn as the outline to trace.</summary>
    public DrawingTemplate? Template
    {
        get => (DrawingTemplate?)GetValue(TemplateProperty);
        set => SetValue(TemplateProperty, value);
    }

    /// <summary>Gets or sets how the template is shown.</summary>
    public DrawingGuideMode GuideMode
    {
        get => (DrawingGuideMode)GetValue(GuideModeProperty);
        set => SetValue(GuideModeProperty, value);
    }

    /// <summary>Gets or sets the strokes shown and fed by the finger.</summary>
    public DrawingSketch? Sketch
    {
        get => (DrawingSketch?)GetValue(SketchProperty);
        set => SetValue(SketchProperty, value);
    }

    /// <inheritdoc />
    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var sheet = Sheet();
        canvas.FillColor = PaperColor;
        canvas.FillRoundedRectangle(sheet, 18);
        canvas.StrokeColor = PaperEdgeColor;
        canvas.StrokeSize = 2;
        canvas.DrawRoundedRectangle(sheet, 18);
        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeLineJoin = LineJoin.Round;

        if (Template is { } template && GuideMode != DrawingGuideMode.Memory)
        {
            var faint = GuideMode == DrawingGuideMode.Faint;
            canvas.StrokeColor = faint ? FaintGuideColor : GuideColor;
            canvas.StrokeSize = faint ? 5 : 8;
            canvas.StrokeDashPattern = faint ? [1.2f, 1.6f] : [1.5f, 1.2f];
            foreach (var path in template.Parts.SelectMany(p => p.Paths))
            {
                canvas.DrawPath(ToPath(path, sheet, smooth: false));
            }

            canvas.StrokeDashPattern = null;
        }

        if (Sketch is { } sketch)
        {
            canvas.StrokeColor = InkColor;
            canvas.StrokeSize = StrokeWidth;
            canvas.FillColor = InkColor;
            foreach (var stroke in sketch.Strokes)
            {
                if (stroke.Count == 1)
                {
                    var dot = ToScreen(stroke[0], sheet);
                    canvas.FillCircle(dot, StrokeWidth / 2);
                    continue;
                }

                canvas.DrawPath(ToPath(stroke, sheet, smooth: true));
            }
        }
    }

    private static PathF ToPath(IReadOnlyList<DrawingPoint> points, RectF sheet, bool smooth)
    {
        var path = new PathF(ToScreen(points[0], sheet));
        if (!smooth || points.Count < 3)
        {
            for (var i = 1; i < points.Count; i++)
            {
                path.LineTo(ToScreen(points[i], sheet));
            }

            return path;
        }

        // Quadratic curves through the midpoints smooth the finger line without moving it away from the touches.
        for (var i = 1; i < points.Count - 1; i++)
        {
            var control = ToScreen(points[i], sheet);
            var next = ToScreen(points[i + 1], sheet);
            path.QuadTo(control, new PointF((control.X + next.X) / 2, (control.Y + next.Y) / 2));
        }

        path.LineTo(ToScreen(points[^1], sheet));
        return path;
    }

    private static PointF ToScreen(DrawingPoint point, RectF sheet) =>
        new(sheet.Left + (float)(point.X * sheet.Width), sheet.Top + (float)(point.Y * sheet.Height));

    private static void OnVisualChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((DrawingCanvasView)bindable).Invalidate();

    private static void OnSketchChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (DrawingCanvasView)bindable;
        if (oldValue is DrawingSketch old)
        {
            old.Changed -= view.OnSketchContentChanged;
        }

        if (newValue is DrawingSketch sketch)
        {
            sketch.Changed += view.OnSketchContentChanged;
        }

        view.Invalidate();
    }

    private void OnSketchContentChanged(object? sender, EventArgs e) => Invalidate();

    private RectF Sheet()
    {
        var side = (float)GameBoardLayout.FitSquare(Width, Height) - (2 * SheetPadding);
        side = Math.Max(side, 1);
        return new RectF(((float)Width - side) / 2, ((float)Height - side) / 2, side, side);
    }

    private void Feed(TouchEventArgs e, Action<DrawingSketch, DrawingPoint> apply)
    {
        if (Sketch is not { } sketch || e.Touches.Length == 0)
        {
            return;
        }

        var sheet = Sheet();
        var touch = e.Touches[0];
        apply(sketch, new DrawingPoint((touch.X - sheet.Left) / sheet.Width, (touch.Y - sheet.Top) / sheet.Height));
    }
}
