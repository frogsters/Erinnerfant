using Erinnerfant.Models;
using Erinnerfant.Services.Gamification;

namespace Erinnerfant.Controls;

/// <summary>
/// The sky behind the large start page header with the elephant (issue #31): a calm gradient, a gentle hint of the mood
/// in the sky and an organic horizon of meadow hills or desert dunes. Colors come from the theme, so it follows light
/// and dark mode.
/// </summary>
public sealed class TamagotchiHeaderBackdropView : GraphicsView
{
    /// <summary>Identifies the <see cref="Scene"/> property.</summary>
    public static readonly BindableProperty SceneProperty =
        BindableProperty.Create(nameof(Scene), typeof(TamagotchiScene), typeof(TamagotchiHeaderBackdropView), TamagotchiScene.Meadow, propertyChanged: Redraw);

    /// <summary>Identifies the <see cref="Mood"/> property.</summary>
    public static readonly BindableProperty MoodProperty =
        BindableProperty.Create(nameof(Mood), typeof(TamagotchiMood), typeof(TamagotchiHeaderBackdropView), TamagotchiMood.Happy, propertyChanged: Redraw);

    /// <summary>Identifies the <see cref="SkyTopColor"/> property.</summary>
    public static readonly BindableProperty SkyTopColorProperty = ColorProperty(nameof(SkyTopColor));

    /// <summary>Identifies the <see cref="SkyBottomColor"/> property.</summary>
    public static readonly BindableProperty SkyBottomColorProperty = ColorProperty(nameof(SkyBottomColor));

    /// <summary>Identifies the <see cref="MeadowColor"/> property.</summary>
    public static readonly BindableProperty MeadowColorProperty = ColorProperty(nameof(MeadowColor));

    /// <summary>Identifies the <see cref="MeadowShadeColor"/> property.</summary>
    public static readonly BindableProperty MeadowShadeColorProperty = ColorProperty(nameof(MeadowShadeColor));

    /// <summary>Identifies the <see cref="DesertColor"/> property.</summary>
    public static readonly BindableProperty DesertColorProperty = ColorProperty(nameof(DesertColor));

    /// <summary>Identifies the <see cref="DesertShadeColor"/> property.</summary>
    public static readonly BindableProperty DesertShadeColorProperty = ColorProperty(nameof(DesertShadeColor));

    /// <summary>
    /// Initializes a new instance of the <see cref="TamagotchiHeaderBackdropView"/> class.
    /// </summary>
    public TamagotchiHeaderBackdropView()
    {
        Drawable = new BackdropDrawable(this);
        InputTransparent = true;
        AutomationProperties.SetIsInAccessibleTree(this, false);
    }

    /// <summary>Gets or sets the landscape.</summary>
    public TamagotchiScene Scene
    {
        get => (TamagotchiScene)GetValue(SceneProperty);
        set => SetValue(SceneProperty, value);
    }

    /// <summary>Gets or sets the elephant's mood, hinted at in the sky.</summary>
    public TamagotchiMood Mood
    {
        get => (TamagotchiMood)GetValue(MoodProperty);
        set => SetValue(MoodProperty, value);
    }

    /// <summary>Gets or sets the top of the sky.</summary>
    public Color SkyTopColor
    {
        get => (Color)GetValue(SkyTopColorProperty);
        set => SetValue(SkyTopColorProperty, value);
    }

    /// <summary>Gets or sets the horizon of the sky.</summary>
    public Color SkyBottomColor
    {
        get => (Color)GetValue(SkyBottomColorProperty);
        set => SetValue(SkyBottomColorProperty, value);
    }

    /// <summary>Gets or sets the front hill of the meadow.</summary>
    public Color MeadowColor
    {
        get => (Color)GetValue(MeadowColorProperty);
        set => SetValue(MeadowColorProperty, value);
    }

    /// <summary>Gets or sets the back hill of the meadow.</summary>
    public Color MeadowShadeColor
    {
        get => (Color)GetValue(MeadowShadeColorProperty);
        set => SetValue(MeadowShadeColorProperty, value);
    }

    /// <summary>Gets or sets the front dune of the desert.</summary>
    public Color DesertColor
    {
        get => (Color)GetValue(DesertColorProperty);
        set => SetValue(DesertColorProperty, value);
    }

    /// <summary>Gets or sets the back dune of the desert.</summary>
    public Color DesertShadeColor
    {
        get => (Color)GetValue(DesertShadeColorProperty);
        set => SetValue(DesertShadeColorProperty, value);
    }

    private static BindableProperty ColorProperty(string name) =>
        BindableProperty.Create(name, typeof(Color), typeof(TamagotchiHeaderBackdropView), Colors.Transparent, propertyChanged: Redraw);

    private static void Redraw(BindableObject bindable, object oldValue, object newValue) => ((TamagotchiHeaderBackdropView)bindable).Invalidate();

    private sealed class BackdropDrawable(TamagotchiHeaderBackdropView view) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF bounds)
        {
            var sky = new LinearGradientPaint
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(0, 1),
                GradientStops = [new PaintGradientStop(0f, view.SkyTopColor), new PaintGradientStop(1f, view.SkyBottomColor)]
            };
            // Android keeps a gradient shader on the paint until the state is restored, which would hide everything drawn after the sky.
            canvas.SaveState();
            canvas.SetFillPaint(sky, bounds);
            canvas.FillRectangle(bounds);
            canvas.RestoreState();

            DrawMoodHint(canvas, bounds, view.Mood);

            var isDesert = view.Scene == TamagotchiScene.Desert;
            var back = isDesert ? view.DesertShadeColor : view.MeadowShadeColor;
            var front = isDesert ? view.DesertColor : view.MeadowColor;
            FillHill(canvas, bounds, back, left: 0.80f, crest: 0.70f, right: 0.76f, crestAt: 0.72f);
            FillHill(canvas, bounds, front, left: 0.86f, crest: 0.80f, right: 0.84f, crestAt: isDesert ? 0.35f : 0.55f);

            if (!isDesert)
            {
                DrawGrass(canvas, bounds, back);
                DrawFlowers(canvas, bounds);
            }
            else
            {
                DrawDesertDetails(canvas, bounds, back);
            }
        }

        /// <summary>A soft sun when happy, a light cloud when sad and a small grey cloud when grumpy; always subtle.</summary>
        private static void DrawMoodHint(ICanvas canvas, RectF bounds, TamagotchiMood mood)
        {
            var radius = bounds.Height * 0.16f;
            var center = new PointF(bounds.Right - (bounds.Width * 0.42f), bounds.Top + (bounds.Height * 0.24f));
            switch (mood.PoseOf())
            {
                case TamagotchiMood.Happy:
                    canvas.FillColor = Color.FromRgba(255, 214, 102, 46);
                    canvas.FillCircle(center, radius * 1.6f);
                    canvas.FillColor = Color.FromRgba(255, 224, 130, 90);
                    canvas.FillCircle(center, radius);
                    break;
                case TamagotchiMood.Sad:
                    FillCloud(canvas, center, radius, Color.FromRgba(255, 255, 255, 40));
                    break;
                default:
                    FillCloud(canvas, center, radius, Color.FromRgba(60, 64, 80, 60));
                    break;
            }
        }

        private static void FillCloud(ICanvas canvas, PointF center, float radius, Color color)
        {
            canvas.FillColor = color;
            canvas.FillEllipse(center.X - (radius * 1.6f), center.Y - (radius * 0.5f), radius * 3.2f, radius * 1.1f);
            canvas.FillCircle(center.X - (radius * 0.4f), center.Y - (radius * 0.3f), radius * 0.7f);
            canvas.FillCircle(center.X + (radius * 0.5f), center.Y - (radius * 0.2f), radius * 0.55f);
        }

        /// <summary>Fills a gentle hill from the left edge over a crest to the right edge; heights are shares of the header.</summary>
        private static void FillHill(ICanvas canvas, RectF bounds, Color color, float left, float crest, float right, float crestAt)
        {
            var path = new PathF();
            path.MoveTo(bounds.Left, bounds.Top + (bounds.Height * left));
            var crestX = bounds.Left + (bounds.Width * crestAt);
            path.CurveTo(
                bounds.Left + (bounds.Width * crestAt * 0.5f), bounds.Top + (bounds.Height * left),
                crestX - (bounds.Width * 0.12f), bounds.Top + (bounds.Height * crest),
                crestX, bounds.Top + (bounds.Height * crest));
            path.CurveTo(
                crestX + (bounds.Width * 0.12f), bounds.Top + (bounds.Height * crest),
                bounds.Right - (bounds.Width * (1 - crestAt) * 0.4f), bounds.Top + (bounds.Height * right),
                bounds.Right, bounds.Top + (bounds.Height * right));
            path.LineTo(bounds.Right, bounds.Bottom);
            path.LineTo(bounds.Left, bounds.Bottom);
            path.Close();
            canvas.FillColor = color;
            canvas.FillPath(path);
        }

        private static void DrawDesertDetails(ICanvas canvas, RectF bounds, Color color)
        {
            canvas.StrokeColor = color;
            canvas.StrokeSize = 1.5f;
            canvas.StrokeLineCap = LineCap.Round;

            // Gentle sand ripples along the front dune.
            for (var x = bounds.Left + 24; x < bounds.Right - 20; x += 70)
            {
                var y = bounds.Bottom - 7;
                canvas.DrawArc(x, y - 3, 22, 6, 200, 340, clockwise: false, closed: false);
            }

            // Two small, calm cactus silhouettes on the lower dune edge.
            foreach (var share in new[] { 0.18f, 0.88f })
            {
                var x = bounds.Left + (bounds.Width * share);
                var y = bounds.Bottom - 4;
                canvas.DrawLine(x, y, x, y - 12);
                canvas.DrawLine(x, y - 6, x - 4, y - 6);
                canvas.DrawLine(x - 4, y - 6, x - 4, y - 10);
                canvas.DrawLine(x, y - 8, x + 4, y - 8);
                canvas.DrawLine(x + 4, y - 8, x + 4, y - 11);
            }
        }

        /// <summary>A few small blossoms in the front meadow, so the friendly landscape reads at a glance.</summary>
        private static void DrawFlowers(ICanvas canvas, RectF bounds)
        {
            var colors = new[] { Color.FromRgba(255, 255, 255, 200), Color.FromRgba(255, 214, 102, 220), Color.FromRgba(255, 170, 190, 210) };
            var index = 0;
            for (var x = bounds.Left + 40; x < bounds.Right; x += 92)
            {
                canvas.FillColor = colors[index++ % colors.Length];
                canvas.FillCircle(x, bounds.Bottom - 12, 2.5f);
            }
        }

        private static void DrawGrass(ICanvas canvas, RectF bounds, Color color)
        {
            canvas.StrokeColor = color;
            canvas.StrokeSize = 1.5f;
            canvas.StrokeLineCap = LineCap.Round;
            for (var x = bounds.Left + 14; x < bounds.Right; x += 46)
            {
                var y = bounds.Bottom - 5;
                canvas.DrawLine(x, y, x - 2, y - 5);
                canvas.DrawLine(x + 3, y, x + 3, y - 6);
                canvas.DrawLine(x + 6, y, x + 8, y - 5);
            }
        }
    }
}
