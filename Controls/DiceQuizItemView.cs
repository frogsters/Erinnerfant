namespace Erinnerfant.Controls;

/// <summary>
/// Draws one item of the "Durchgerüttelt" (issue #35) crisply at any size: a die face with its pips or a color swatch.
/// Symbols, digits and words are shown as text on top of the tile.
/// </summary>
public sealed class DiceQuizItemView : GraphicsView
{
    /// <summary>Bindable property of <see cref="Pips"/>.</summary>
    public static readonly BindableProperty PipsProperty =
        BindableProperty.Create(nameof(Pips), typeof(int), typeof(DiceQuizItemView), 0, propertyChanged: Redraw);

    /// <summary>Bindable property of <see cref="ColorHex"/>.</summary>
    public static readonly BindableProperty ColorHexProperty =
        BindableProperty.Create(nameof(ColorHex), typeof(string), typeof(DiceQuizItemView), propertyChanged: Redraw);

    /// <summary>
    /// Initializes a new instance of the <see cref="DiceQuizItemView"/> class.
    /// </summary>
    public DiceQuizItemView()
    {
        Drawable = new ItemDrawable(this);
        InputTransparent = true;
    }

    /// <summary>Gets or sets the face of a die from 1 to 6, or 0 for no die.</summary>
    public int Pips
    {
        get => (int)GetValue(PipsProperty);
        set => SetValue(PipsProperty, value);
    }

    /// <summary>Gets or sets the color of a swatch, or <c>null</c> for no swatch.</summary>
    public string? ColorHex
    {
        get => (string?)GetValue(ColorHexProperty);
        set => SetValue(ColorHexProperty, value);
    }

    private static void Redraw(BindableObject bindable, object oldValue, object newValue) => ((DiceQuizItemView)bindable).Invalidate();

    private sealed class ItemDrawable(DiceQuizItemView view) : IDrawable
    {
        // Pip positions on a 3×3 grid for the faces 1 to 6.
        private static readonly (int Column, int Row)[][] Faces =
        [
            [],
            [(1, 1)],
            [(0, 0), (2, 2)],
            [(0, 0), (1, 1), (2, 2)],
            [(0, 0), (2, 0), (0, 2), (2, 2)],
            [(0, 0), (2, 0), (1, 1), (0, 2), (2, 2)],
            [(0, 0), (2, 0), (0, 1), (2, 1), (0, 2), (2, 2)]
        ];

        public void Draw(ICanvas canvas, RectF bounds)
        {
            var side = Math.Min(bounds.Width, bounds.Height) - 6;
            if (side <= 0)
            {
                return;
            }

            var square = new RectF(bounds.Center.X - (side / 2), bounds.Center.Y - (side / 2), side, side);
            if (view.Pips is >= 1 and <= 6)
            {
                canvas.FillColor = Colors.White;
                canvas.StrokeColor = Color.FromArgb("#5D4037");
                canvas.StrokeSize = 3;
                canvas.FillRoundedRectangle(square, side * 0.18f);
                canvas.DrawRoundedRectangle(square, side * 0.18f);
                canvas.FillColor = Color.FromArgb("#263238");
                var radius = side * 0.09f;
                foreach (var (column, row) in Faces[view.Pips])
                {
                    canvas.FillCircle(square.Left + (side * (0.25f + (0.25f * column))), square.Top + (side * (0.25f + (0.25f * row))), radius);
                }
            }
            else if (!string.IsNullOrEmpty(view.ColorHex))
            {
                canvas.FillColor = Color.FromArgb(view.ColorHex);
                canvas.StrokeColor = Color.FromArgb("#5D4037");
                canvas.StrokeSize = 3;
                canvas.FillCircle(square.Center, side / 2);
                canvas.DrawCircle(square.Center, side / 2);
            }
        }
    }
}
