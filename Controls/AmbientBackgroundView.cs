namespace Erinnerfant.Controls;

/// <summary>
/// The very subtle ambient background of the start page in the normal view (issue #29): a soft vertical gradient with
/// three barely visible, calm light waves. Colors come from the theme, so it follows light and dark mode.
/// </summary>
public sealed class AmbientBackgroundView : GraphicsView
{
    /// <summary>Identifies the <see cref="TopColor"/> property.</summary>
    public static readonly BindableProperty TopColorProperty = ColorProperty(nameof(TopColor));

    /// <summary>Identifies the <see cref="MiddleColor"/> property.</summary>
    public static readonly BindableProperty MiddleColorProperty = ColorProperty(nameof(MiddleColor));

    /// <summary>Identifies the <see cref="BottomColor"/> property.</summary>
    public static readonly BindableProperty BottomColorProperty = ColorProperty(nameof(BottomColor));

    /// <summary>Identifies the <see cref="WaveCoolColor"/> property.</summary>
    public static readonly BindableProperty WaveCoolColorProperty = ColorProperty(nameof(WaveCoolColor));

    /// <summary>Identifies the <see cref="WaveFreshColor"/> property.</summary>
    public static readonly BindableProperty WaveFreshColorProperty = ColorProperty(nameof(WaveFreshColor));

    /// <summary>Identifies the <see cref="WaveWarmColor"/> property.</summary>
    public static readonly BindableProperty WaveWarmColorProperty = ColorProperty(nameof(WaveWarmColor));

    /// <summary>Identifies the <see cref="WaveOpacity"/> property.</summary>
    public static readonly BindableProperty WaveOpacityProperty =
        BindableProperty.Create(nameof(WaveOpacity), typeof(double), typeof(AmbientBackgroundView), 0.12, propertyChanged: Redraw);

    /// <summary>
    /// Initializes a new instance of the <see cref="AmbientBackgroundView"/> class.
    /// </summary>
    public AmbientBackgroundView()
    {
        Drawable = new AmbientDrawable(this);
        InputTransparent = true;
        AutomationProperties.SetIsInAccessibleTree(this, false);
    }

    /// <summary>Gets or sets the top gradient stop.</summary>
    public Color TopColor
    {
        get => (Color)GetValue(TopColorProperty);
        set => SetValue(TopColorProperty, value);
    }

    /// <summary>Gets or sets the middle gradient stop.</summary>
    public Color MiddleColor
    {
        get => (Color)GetValue(MiddleColorProperty);
        set => SetValue(MiddleColorProperty, value);
    }

    /// <summary>Gets or sets the bottom gradient stop.</summary>
    public Color BottomColor
    {
        get => (Color)GetValue(BottomColorProperty);
        set => SetValue(BottomColorProperty, value);
    }

    /// <summary>Gets or sets the blue light wave.</summary>
    public Color WaveCoolColor
    {
        get => (Color)GetValue(WaveCoolColorProperty);
        set => SetValue(WaveCoolColorProperty, value);
    }

    /// <summary>Gets or sets the green light wave.</summary>
    public Color WaveFreshColor
    {
        get => (Color)GetValue(WaveFreshColorProperty);
        set => SetValue(WaveFreshColorProperty, value);
    }

    /// <summary>Gets or sets the warm light wave.</summary>
    public Color WaveWarmColor
    {
        get => (Color)GetValue(WaveWarmColorProperty);
        set => SetValue(WaveWarmColorProperty, value);
    }

    /// <summary>Gets or sets the opacity of the waves.</summary>
    public double WaveOpacity
    {
        get => (double)GetValue(WaveOpacityProperty);
        set => SetValue(WaveOpacityProperty, value);
    }

    private static BindableProperty ColorProperty(string name) =>
        BindableProperty.Create(name, typeof(Color), typeof(AmbientBackgroundView), Colors.Transparent, propertyChanged: Redraw);

    private static void Redraw(BindableObject bindable, object oldValue, object newValue) => ((AmbientBackgroundView)bindable).Invalidate();

    private sealed class AmbientDrawable(AmbientBackgroundView view) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var gradient = new LinearGradientPaint
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(0, 1),
                GradientStops =
                [
                    new PaintGradientStop(0f, view.TopColor),
                    new PaintGradientStop(0.55f, view.MiddleColor),
                    new PaintGradientStop(1f, view.BottomColor)
                ]
            };
            canvas.SetFillPaint(gradient, dirtyRect);
            canvas.FillRectangle(dirtyRect);

            var alpha = (float)view.WaveOpacity;
            FillWave(canvas, dirtyRect, view.WaveCoolColor.WithAlpha(alpha), baseline: 0.2f, swing: 0.06f, mirrored: false);
            FillWave(canvas, dirtyRect, view.WaveFreshColor.WithAlpha(alpha), baseline: 0.52f, swing: 0.08f, mirrored: true);
            FillWave(canvas, dirtyRect, view.WaveWarmColor.WithAlpha(alpha), baseline: 0.8f, swing: 0.05f, mirrored: false);
        }

        /// <summary>Fills a soft band whose upper and lower edges are gentle, offset curves.</summary>
        private static void FillWave(ICanvas canvas, RectF bounds, Color color, float baseline, float swing, bool mirrored)
        {
            var width = bounds.Width;
            var height = bounds.Height;
            var top = bounds.Top + (baseline * height);
            var amplitude = swing * height * (mirrored ? -1 : 1);
            var band = 0.14f * height;

            var path = new PathF();
            path.MoveTo(bounds.Left, top);
            path.CurveTo(bounds.Left + (width * 0.3f), top - amplitude, bounds.Left + (width * 0.62f), top + amplitude, bounds.Right, top - (amplitude * 0.5f));
            path.LineTo(bounds.Right, top - (amplitude * 0.5f) + band);
            path.CurveTo(bounds.Left + (width * 0.66f), top + amplitude + band, bounds.Left + (width * 0.34f), top - (amplitude * 0.6f) + band, bounds.Left, top + (band * 0.8f));
            path.Close();

            canvas.FillColor = color;
            canvas.FillPath(path);
        }
    }
}
