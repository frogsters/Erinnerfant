namespace Erinnerfant.Controls;

/// <summary>
/// The Formula 1 starting gantry of "Startampel" (issue #45): five lamps on a dark bar. The lamps of the current task
/// light up red one after another; lamps not used by the task stay dark grey.
/// </summary>
public sealed class StroopStartLightsView : GraphicsView, IDrawable
{
    /// <summary>The number of lamps on the gantry.</summary>
    public const int LampCount = 5;

    /// <summary>Identifies the <see cref="LitCount"/> bindable property.</summary>
    public static readonly BindableProperty LitCountProperty =
        BindableProperty.Create(nameof(LitCount), typeof(int), typeof(StroopStartLightsView), 0, propertyChanged: OnLightsChanged);

    /// <summary>Identifies the <see cref="ActiveCount"/> bindable property.</summary>
    public static readonly BindableProperty ActiveCountProperty =
        BindableProperty.Create(nameof(ActiveCount), typeof(int), typeof(StroopStartLightsView), LampCount, propertyChanged: OnLightsChanged);

    private static readonly Color BarColor = Color.FromArgb("#263238");
    private static readonly Color HousingColor = Color.FromArgb("#11181C");
    private static readonly Color LitColor = Color.FromArgb("#FF3B30");
    private static readonly Color GlowColor = Color.FromArgb("#66FF3B30");
    private static readonly Color ReadyColor = Color.FromArgb("#5A1E1B");
    private static readonly Color UnusedColor = Color.FromArgb("#3E4A50");

    /// <summary>
    /// Initializes a new instance of the <see cref="StroopStartLightsView"/> class.
    /// </summary>
    public StroopStartLightsView()
    {
        Drawable = this;
        HeightRequest = 84;
        AutomationProperties.SetIsInAccessibleTree(this, true);
    }

    /// <summary>Gets or sets the number of lamps lit, from the left.</summary>
    public int LitCount
    {
        get => (int)GetValue(LitCountProperty);
        set => SetValue(LitCountProperty, value);
    }

    /// <summary>Gets or sets the number of lamps the current task uses, from the left.</summary>
    public int ActiveCount
    {
        get => (int)GetValue(ActiveCountProperty);
        set => SetValue(ActiveCountProperty, value);
    }

    /// <inheritdoc />
    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        const float padding = 8;
        var bar = new RectF(padding, padding, dirtyRect.Width - (2 * padding), dirtyRect.Height - (2 * padding));
        canvas.FillColor = BarColor;
        canvas.FillRoundedRectangle(bar, 18);

        var slot = bar.Width / LampCount;
        var radius = Math.Min(slot, bar.Height) * 0.34f;
        for (var lamp = 0; lamp < LampCount; lamp++)
        {
            var centerX = bar.Left + (slot * (lamp + 0.5f));
            var centerY = bar.Center.Y;
            canvas.FillColor = HousingColor;
            canvas.FillCircle(centerX, centerY, radius + 5);
            var isLit = lamp < LitCount;
            if (isLit)
            {
                canvas.FillColor = GlowColor;
                canvas.FillCircle(centerX, centerY, radius + 4);
            }

            canvas.FillColor = isLit ? LitColor : lamp < ActiveCount ? ReadyColor : UnusedColor;
            canvas.FillCircle(centerX, centerY, radius);
        }
    }

    private static void OnLightsChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((StroopStartLightsView)bindable).Invalidate();
}
