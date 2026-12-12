using System.Windows.Input;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.Controls;

/// <summary>
/// The board of "Blitzschnell" (issue #47): draws the large red field with a white ring and the short yellow flash, a
/// rounded square so it differs in shape as well as in color, and reports a touch the moment the finger lands – on the
/// red field or beside it – so no reaction time contains the release of the finger.
/// </summary>
public sealed class ReactionBoardView : GraphicsView, IDrawable
{
    /// <summary>Identifies the <see cref="IsTargetVisible"/> bindable property.</summary>
    public static readonly BindableProperty IsTargetVisibleProperty = Create(nameof(IsTargetVisible), typeof(bool), false);

    /// <summary>Identifies the <see cref="TargetX"/> bindable property.</summary>
    public static readonly BindableProperty TargetXProperty = Create(nameof(TargetX), typeof(double), 0.5);

    /// <summary>Identifies the <see cref="TargetY"/> bindable property.</summary>
    public static readonly BindableProperty TargetYProperty = Create(nameof(TargetY), typeof(double), 0.5);

    /// <summary>Identifies the <see cref="TargetSize"/> bindable property.</summary>
    public static readonly BindableProperty TargetSizeProperty = Create(nameof(TargetSize), typeof(double), 0.4);

    /// <summary>Identifies the <see cref="IsFlashVisible"/> bindable property.</summary>
    public static readonly BindableProperty IsFlashVisibleProperty = Create(nameof(IsFlashVisible), typeof(bool), false);

    /// <summary>Identifies the <see cref="FlashX"/> bindable property.</summary>
    public static readonly BindableProperty FlashXProperty = Create(nameof(FlashX), typeof(double), 0.5);

    /// <summary>Identifies the <see cref="FlashY"/> bindable property.</summary>
    public static readonly BindableProperty FlashYProperty = Create(nameof(FlashY), typeof(double), 0.5);

    /// <summary>Identifies the <see cref="TargetTappedCommand"/> bindable property.</summary>
    public static readonly BindableProperty TargetTappedCommandProperty =
        BindableProperty.Create(nameof(TargetTappedCommand), typeof(ICommand), typeof(ReactionBoardView));

    /// <summary>Identifies the <see cref="BoardTappedCommand"/> bindable property.</summary>
    public static readonly BindableProperty BoardTappedCommandProperty =
        BindableProperty.Create(nameof(BoardTappedCommand), typeof(ICommand), typeof(ReactionBoardView));

    private static readonly Color TargetColor = Color.FromArgb("#FF3B30");
    private static readonly Color TargetGlowColor = Color.FromArgb("#55FF3B30");
    private static readonly Color RingColor = Colors.White;
    private static readonly Color FlashColor = Color.FromArgb("#FFD23F");

    /// <summary>
    /// Initializes a new instance of the <see cref="ReactionBoardView"/> class.
    /// </summary>
    public ReactionBoardView()
    {
        Drawable = this;
        BackgroundColor = Colors.Transparent;
        AutomationProperties.SetIsInAccessibleTree(this, true);
        StartInteraction += OnStartInteraction;
    }

    /// <summary>Gets or sets a value indicating whether the red field is shown.</summary>
    public bool IsTargetVisible
    {
        get => (bool)GetValue(IsTargetVisibleProperty);
        set => SetValue(IsTargetVisibleProperty, value);
    }

    /// <summary>Gets or sets the horizontal position of the red field from 0 to 1.</summary>
    public double TargetX
    {
        get => (double)GetValue(TargetXProperty);
        set => SetValue(TargetXProperty, value);
    }

    /// <summary>Gets or sets the vertical position of the red field from 0 to 1.</summary>
    public double TargetY
    {
        get => (double)GetValue(TargetYProperty);
        set => SetValue(TargetYProperty, value);
    }

    /// <summary>Gets or sets the diameter of the red field as a share of the shorter board side.</summary>
    public double TargetSize
    {
        get => (double)GetValue(TargetSizeProperty);
        set => SetValue(TargetSizeProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the yellow flash is shown.</summary>
    public bool IsFlashVisible
    {
        get => (bool)GetValue(IsFlashVisibleProperty);
        set => SetValue(IsFlashVisibleProperty, value);
    }

    /// <summary>Gets or sets the horizontal position of the yellow flash from 0 to 1.</summary>
    public double FlashX
    {
        get => (double)GetValue(FlashXProperty);
        set => SetValue(FlashXProperty, value);
    }

    /// <summary>Gets or sets the vertical position of the yellow flash from 0 to 1.</summary>
    public double FlashY
    {
        get => (double)GetValue(FlashYProperty);
        set => SetValue(FlashYProperty, value);
    }

    /// <summary>Gets or sets the command run when the red field is touched.</summary>
    public ICommand? TargetTappedCommand
    {
        get => (ICommand?)GetValue(TargetTappedCommandProperty);
        set => SetValue(TargetTappedCommandProperty, value);
    }

    /// <summary>Gets or sets the command run when the board is touched beside the red field.</summary>
    public ICommand? BoardTappedCommand
    {
        get => (ICommand?)GetValue(BoardTappedCommandProperty);
        set => SetValue(BoardTappedCommandProperty, value);
    }

    /// <inheritdoc />
    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (IsFlashVisible)
        {
            var (x, y, radius) = ReactionBoardGeometry.Place(dirtyRect.Width, dirtyRect.Height, FlashX, FlashY, TargetSize);
            var side = (float)(radius * 1.7);
            canvas.FillColor = FlashColor;
            canvas.FillRoundedRectangle((float)x - (side / 2), (float)y - (side / 2), side, side, side * 0.18f);
        }

        if (IsTargetVisible)
        {
            var (x, y, radius) = ReactionBoardGeometry.Place(dirtyRect.Width, dirtyRect.Height, TargetX, TargetY, TargetSize);
            canvas.FillColor = TargetGlowColor;
            canvas.FillCircle((float)x, (float)y, (float)radius);
            canvas.FillColor = RingColor;
            canvas.FillCircle((float)x, (float)y, (float)(radius * 0.9));
            canvas.FillColor = TargetColor;
            canvas.FillCircle((float)x, (float)y, (float)(radius * 0.8));
        }
    }

    private static BindableProperty Create(string name, Type type, object defaultValue) =>
        BindableProperty.Create(name, type, typeof(ReactionBoardView), defaultValue, propertyChanged: (b, _, _) => ((ReactionBoardView)b).Invalidate());

    private void OnStartInteraction(object? sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0)
        {
            return;
        }

        var touch = e.Touches[0];
        var onTarget = IsTargetVisible && ReactionBoardGeometry.Hits(Width, Height, TargetX, TargetY, TargetSize, touch.X, touch.Y);
        var command = onTarget ? TargetTappedCommand : BoardTappedCommand;
        if (command?.CanExecute(null) == true)
        {
            command.Execute(null);
        }
    }
}
