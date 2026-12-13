using Erinnerfant.Services.Dashboard;

namespace Erinnerfant.Controls;

/// <summary>
/// The subtle picture of a place tile on the start page (issue #29): a house, a pharmacy cross, a school or soft
/// hills with a pin, drawn as light vector shapes that fill this view, so no image file or network is needed. The
/// view gets its own layout cell beside or above the text, never behind it (issue #67).
/// </summary>
public sealed class PlaceTileArtView : GraphicsView
{
    /// <summary>Identifies the <see cref="Art"/> property.</summary>
    public static readonly BindableProperty ArtProperty =
        BindableProperty.Create(nameof(Art), typeof(PlaceTileArt), typeof(PlaceTileArtView), PlaceTileArt.Generic, propertyChanged: Redraw);

    /// <summary>Identifies the <see cref="ArtColor"/> property.</summary>
    public static readonly BindableProperty ArtColorProperty =
        BindableProperty.Create(nameof(ArtColor), typeof(Color), typeof(PlaceTileArtView), Colors.Gray, propertyChanged: Redraw);

    /// <summary>Opacity of the picture; low enough to keep the tile text clearly readable.</summary>
    private const float ArtOpacity = 0.16f;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlaceTileArtView"/> class.
    /// </summary>
    public PlaceTileArtView()
    {
        Drawable = new ArtDrawable(this);
        InputTransparent = true;
        AutomationProperties.SetIsInAccessibleTree(this, false);
    }

    /// <summary>Gets or sets the picture.</summary>
    public PlaceTileArt Art
    {
        get => (PlaceTileArt)GetValue(ArtProperty);
        set => SetValue(ArtProperty, value);
    }

    /// <summary>Gets or sets the line color of the picture.</summary>
    public Color ArtColor
    {
        get => (Color)GetValue(ArtColorProperty);
        set => SetValue(ArtColorProperty, value);
    }

    private static void Redraw(BindableObject bindable, object oldValue, object newValue) => ((PlaceTileArtView)bindable).Invalidate();

    private sealed class ArtDrawable(PlaceTileArtView view) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            // The picture fills this view, which the tile places in its own cell away from the text.
            var size = Math.Min(dirtyRect.Width, dirtyRect.Height);
            var area = new RectF(dirtyRect.Center.X - (size / 2f), dirtyRect.Center.Y - (size / 2f), size, size);

            canvas.FillColor = view.ArtColor.WithAlpha(ArtOpacity);
            canvas.StrokeColor = view.ArtColor.WithAlpha(ArtOpacity * 1.6f);
            canvas.StrokeSize = Math.Max(2f, size * 0.03f);

            switch (view.Art)
            {
                case PlaceTileArt.House:
                    DrawHouse(canvas, area);
                    break;
                case PlaceTileArt.Pharmacy:
                    DrawPharmacy(canvas, area);
                    break;
                case PlaceTileArt.School:
                    DrawSchool(canvas, area);
                    break;
                default:
                    DrawHills(canvas, area);
                    break;
            }
        }

        private static void DrawHouse(ICanvas canvas, RectF a)
        {
            var roof = new PathF();
            roof.MoveTo(a.Left, a.Top + (a.Height * 0.45f));
            roof.LineTo(a.Center.X, a.Top + (a.Height * 0.08f));
            roof.LineTo(a.Right, a.Top + (a.Height * 0.45f));
            roof.Close();
            canvas.FillPath(roof);

            var body = new RectF(a.Left + (a.Width * 0.14f), a.Top + (a.Height * 0.45f), a.Width * 0.72f, a.Height * 0.55f);
            canvas.FillRectangle(body);
            canvas.DrawRectangle(new RectF(body.Left + (body.Width * 0.42f), body.Top + (body.Height * 0.4f), body.Width * 0.18f, body.Height * 0.6f));
            canvas.DrawRectangle(new RectF(body.Left + (body.Width * 0.1f), body.Top + (body.Height * 0.18f), body.Width * 0.22f, body.Height * 0.22f));
            canvas.DrawRectangle(new RectF(body.Left + (body.Width * 0.68f), body.Top + (body.Height * 0.18f), body.Width * 0.22f, body.Height * 0.22f));
        }

        private static void DrawPharmacy(ICanvas canvas, RectF a)
        {
            var arm = a.Width * 0.26f;
            var length = a.Width * 0.7f;
            var center = a.Center;
            canvas.FillRoundedRectangle(new RectF(center.X - (arm / 2), center.Y - (length / 2), arm, length), arm * 0.2f);
            canvas.FillRoundedRectangle(new RectF(center.X - (length / 2), center.Y - (arm / 2), length, arm), arm * 0.2f);
            canvas.DrawCircle(center, a.Width * 0.47f);
        }

        private static void DrawSchool(ICanvas canvas, RectF a)
        {
            var tower = new RectF(a.Center.X - (a.Width * 0.1f), a.Top + (a.Height * 0.12f), a.Width * 0.2f, a.Height * 0.3f);
            var spire = new PathF();
            spire.MoveTo(tower.Left - (a.Width * 0.03f), tower.Top);
            spire.LineTo(tower.Center.X, a.Top);
            spire.LineTo(tower.Right + (a.Width * 0.03f), tower.Top);
            spire.Close();
            canvas.FillPath(spire);
            canvas.FillRectangle(tower);

            var gable = new PathF();
            gable.MoveTo(a.Left, a.Top + (a.Height * 0.55f));
            gable.LineTo(a.Center.X, a.Top + (a.Height * 0.36f));
            gable.LineTo(a.Right, a.Top + (a.Height * 0.55f));
            gable.Close();
            canvas.FillPath(gable);

            var body = new RectF(a.Left + (a.Width * 0.06f), a.Top + (a.Height * 0.55f), a.Width * 0.88f, a.Height * 0.45f);
            canvas.FillRectangle(body);
            canvas.DrawCircle(new PointF(tower.Center.X, tower.Top + (tower.Height * 0.45f)), tower.Width * 0.3f);

            for (var i = 0; i < 4; i++)
            {
                var x = body.Left + (body.Width * (0.08f + (i * 0.24f)));
                canvas.DrawRectangle(new RectF(x, body.Top + (body.Height * 0.2f), body.Width * 0.12f, body.Height * 0.3f));
            }
        }

        private static void DrawHills(ICanvas canvas, RectF a)
        {
            var hills = new PathF();
            hills.MoveTo(a.Left, a.Bottom);
            hills.CurveTo(a.Left + (a.Width * 0.2f), a.Top + (a.Height * 0.55f), a.Left + (a.Width * 0.45f), a.Top + (a.Height * 0.6f), a.Center.X, a.Top + (a.Height * 0.78f));
            hills.CurveTo(a.Left + (a.Width * 0.7f), a.Top + (a.Height * 0.5f), a.Left + (a.Width * 0.9f), a.Top + (a.Height * 0.55f), a.Right, a.Top + (a.Height * 0.7f));
            hills.LineTo(a.Right, a.Bottom);
            hills.Close();
            canvas.FillPath(hills);

            var pin = new PointF(a.Left + (a.Width * 0.62f), a.Top + (a.Height * 0.28f));
            var radius = a.Width * 0.12f;
            var needle = new PathF();
            needle.MoveTo(pin.X - (radius * 0.8f), pin.Y + (radius * 0.4f));
            needle.LineTo(pin.X, pin.Y + (radius * 2.4f));
            needle.LineTo(pin.X + (radius * 0.8f), pin.Y + (radius * 0.4f));
            needle.Close();
            canvas.FillPath(needle);
            canvas.FillCircle(pin, radius);
        }
    }
}
