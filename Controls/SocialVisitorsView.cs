using System.Diagnostics;
using Erinnerfant.Services.Dashboard;

namespace Erinnerfant.Controls;

/// <summary>
/// The small visitor animals beside the elephant on the start page horizon (issue #33), drawn as vector art in the
/// slots of <see cref="SocialVisitorGeometry"/>. They hop gently while animations run and simply rest otherwise.
/// </summary>
public sealed class SocialVisitorsView : GraphicsView
{
    /// <summary>Identifies the <see cref="Visitors"/> property.</summary>
    public static readonly BindableProperty VisitorsProperty =
        BindableProperty.Create(nameof(Visitors), typeof(IReadOnlyList<SocialVisitorKind>), typeof(SocialVisitorsView), Array.Empty<SocialVisitorKind>(), propertyChanged: OnMotionChanged);

    /// <summary>Identifies the <see cref="IsAnimated"/> property.</summary>
    public static readonly BindableProperty IsAnimatedProperty =
        BindableProperty.Create(nameof(IsAnimated), typeof(bool), typeof(SocialVisitorsView), true, propertyChanged: OnMotionChanged);

    /// <summary>Identifies the <see cref="IsActive"/> property.</summary>
    public static readonly BindableProperty IsActiveProperty =
        BindableProperty.Create(nameof(IsActive), typeof(bool), typeof(SocialVisitorsView), false, propertyChanged: OnMotionChanged);

    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(50);

    private readonly Stopwatch _clock = new();
    private IDispatcherTimer? _timer;

    /// <summary>
    /// Initializes a new instance of the <see cref="SocialVisitorsView"/> class.
    /// </summary>
    public SocialVisitorsView()
    {
        Drawable = new VisitorsDrawable(this);
        InputTransparent = true;
        AutomationProperties.SetIsInAccessibleTree(this, false);
    }

    /// <summary>Gets or sets the visitors, the first one next to the elephant.</summary>
    public IReadOnlyList<SocialVisitorKind> Visitors
    {
        get => (IReadOnlyList<SocialVisitorKind>)GetValue(VisitorsProperty);
        set => SetValue(VisitorsProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the visitors may move; off when the device reduces motion.</summary>
    public bool IsAnimated
    {
        get => (bool)GetValue(IsAnimatedProperty);
        set => SetValue(IsAnimatedProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the visitors are on stage; they only move while active.</summary>
    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    private bool IsMoving => IsActive && IsAnimated && Visitors.Count > 0;

    /// <summary>Stops the motion, e.g. when the start page is left.</summary>
    public void Stop()
    {
        _timer?.Stop();
        _clock.Reset();
    }

    private static void OnMotionChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (SocialVisitorsView)bindable;
        if (!view.IsMoving)
        {
            view.Stop();
        }
        else
        {
            if (view._timer is null && view.Dispatcher is { } dispatcher)
            {
                view._timer = dispatcher.CreateTimer();
                view._timer.Interval = FrameInterval;
                view._timer.Tick += (_, _) => view.Invalidate();
            }

            if (view._timer is { IsRunning: false })
            {
                view._clock.Restart();
                view._timer.Start();
            }
        }

        view.Invalidate();
    }

    private sealed class VisitorsDrawable(SocialVisitorsView view) : IDrawable
    {
        private static readonly Color Outline = Color.FromArgb("#4A3F35");
        private static readonly Color Ink = Color.FromArgb("#24324F");
        private static readonly Color BirdBody = Color.FromArgb("#F2A65A");
        private static readonly Color BirdWing = Color.FromArgb("#D9783B");
        private static readonly Color Beak = Color.FromArgb("#F6C945");
        private static readonly Color HedgehogSpikes = Color.FromArgb("#8A6A4F");
        private static readonly Color HedgehogFace = Color.FromArgb("#E8CFAE");
        private static readonly Color Meerkat = Color.FromArgb("#C9A274");
        private static readonly Color MeerkatBelly = Color.FromArgb("#EBD5B3");
        private static readonly Color Fennec = Color.FromArgb("#E7B77C");
        private static readonly Color FennecLight = Color.FromArgb("#FBE8CC");

        public void Draw(ICanvas canvas, RectF bounds)
        {
            var visitors = view.Visitors;
            var scale = Math.Min(bounds.Width / SocialVisitorGeometry.CanvasWidth, bounds.Height / SocialVisitorGeometry.CanvasHeight);
            if (scale <= 0 || visitors.Count == 0)
            {
                return;
            }

            var seconds = view.IsMoving ? view._clock.Elapsed.TotalSeconds : 0;
            canvas.SaveState();
            canvas.Translate(bounds.Right - (SocialVisitorGeometry.CanvasWidth * scale), bounds.Bottom - (SocialVisitorGeometry.CanvasHeight * scale));
            canvas.Scale(scale, scale);
            canvas.StrokeColor = Outline;
            canvas.StrokeSize = 1.2f;
            canvas.StrokeLineCap = LineCap.Round;

            for (var slot = 0; slot < Math.Min(visitors.Count, SocialVisitorPolicy.MaxVisitors); slot++)
            {
                var kind = visitors[slot];
                canvas.SaveState();
                canvas.Translate(SocialVisitorGeometry.SlotLeft(slot), -SocialVisitorGeometry.Lift(kind, seconds, slot));
                switch (kind)
                {
                    case SocialVisitorKind.Bird:
                        DrawBird(canvas);
                        break;
                    case SocialVisitorKind.Hedgehog:
                        DrawHedgehog(canvas);
                        break;
                    case SocialVisitorKind.Meerkat:
                        DrawMeerkat(canvas);
                        break;
                    default:
                        DrawFennec(canvas);
                        break;
                }

                canvas.RestoreState();
            }

            canvas.RestoreState();
        }

        private static void DrawBird(ICanvas canvas)
        {
            canvas.DrawLine(16, 34, 16, 38);
            canvas.DrawLine(20, 34, 20, 38);
            canvas.FillColor = BirdWing;
            var tail = new PathF(11, 28);
            tail.LineTo(6, 24);
            tail.LineTo(8, 31);
            tail.Close();
            canvas.FillPath(tail);
            canvas.FillColor = BirdBody;
            canvas.FillEllipse(10, 23, 16, 12);
            canvas.FillCircle(24, 23, 4);
            canvas.FillColor = BirdWing;
            canvas.FillEllipse(12, 26, 9, 6);
            canvas.FillColor = Beak;
            var beak = new PathF(27.5f, 21.5f);
            beak.LineTo(30, 23);
            beak.LineTo(27.5f, 24.5f);
            beak.Close();
            canvas.FillPath(beak);
            canvas.FillColor = Ink;
            canvas.FillCircle(25, 22, 1);
        }

        private static void DrawHedgehog(ICanvas canvas)
        {
            canvas.FillColor = HedgehogSpikes;
            var spikes = new PathF(5, 31);
            for (var x = 7f; x <= 25; x += 3)
            {
                spikes.LineTo(x, x is > 10 and < 22 ? 20 : 23);
                spikes.LineTo(x + 1.5f, 26);
            }

            spikes.LineTo(28, 30);
            spikes.LineTo(5, 34);
            spikes.Close();
            canvas.FillPath(spikes);
            canvas.FillEllipse(5, 23, 24, 13);
            canvas.FillColor = HedgehogFace;
            canvas.FillEllipse(24, 27, 9, 7);
            canvas.FillColor = Ink;
            canvas.FillCircle(32, 30.5f, 1);
            canvas.FillCircle(27.5f, 29.5f, 0.9f);
            canvas.FillColor = Outline;
            canvas.FillCircle(12, 36.5f, 1.5f);
            canvas.FillCircle(24, 36.5f, 1.5f);
        }

        private static void DrawMeerkat(ICanvas canvas)
        {
            canvas.FillColor = Meerkat;
            canvas.FillEllipse(13, 16, 10, 20);
            canvas.FillEllipse(14, 8, 10, 9);
            canvas.FillColor = MeerkatBelly;
            canvas.FillEllipse(15, 20, 6, 14);
            canvas.FillColor = Meerkat;
            canvas.FillEllipse(20, 19, 4, 7);
            canvas.DrawLine(15, 36, 13, 38);
            canvas.DrawLine(21, 36, 23, 38);
            canvas.FillColor = Ink;
            canvas.FillCircle(21, 11.5f, 1);
            canvas.FillCircle(24, 13, 0.8f);
        }

        private static void DrawFennec(ICanvas canvas)
        {
            canvas.FillColor = Fennec;
            canvas.FillEllipse(2, 26, 10, 6);
            canvas.FillRectangle(12, 31, 3, 6);
            canvas.FillRectangle(22, 31, 3, 6);
            canvas.FillEllipse(8, 24, 20, 10);
            var ears = new PathF(23, 21);
            ears.LineTo(24, 12);
            ears.LineTo(27, 20);
            ears.MoveTo(28, 20);
            ears.LineTo(31, 12);
            ears.LineTo(31.5f, 22);
            canvas.FillPath(ears);
            canvas.FillCircle(27, 24, 5);
            canvas.FillColor = FennecLight;
            canvas.FillEllipse(4, 27, 4, 3);
            canvas.FillColor = Ink;
            canvas.FillCircle(29, 23, 1);
            canvas.FillCircle(32, 25.5f, 0.9f);
        }
    }
}
