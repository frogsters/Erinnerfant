using System.Diagnostics;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Gamification;

namespace Erinnerfant.Controls;

/// <summary>
/// The Erinnerfant elephant in the start page header (issue #31), drawn as vector art with a pose for each mood. It
/// trots in from the right when the start page appears and then moves calmly in its mood: a cheerful bounce when happy,
/// a slow sigh when sad and a short comic stomp when grumpy. Without animations it simply rests in its pose. The canvas
/// leaves safe margins around the art (<see cref="ElephantGeometry"/>) so nothing that moves is ever clipped.
/// </summary>
public sealed class ElephantMascotView : GraphicsView
{
    /// <summary>Identifies the <see cref="Mood"/> property.</summary>
    public static readonly BindableProperty MoodProperty =
        BindableProperty.Create(nameof(Mood), typeof(TamagotchiMood), typeof(ElephantMascotView), TamagotchiMood.Happy, propertyChanged: OnMoodChanged);

    /// <summary>Identifies the <see cref="IsAnimated"/> property.</summary>
    public static readonly BindableProperty IsAnimatedProperty =
        BindableProperty.Create(nameof(IsAnimated), typeof(bool), typeof(ElephantMascotView), true, propertyChanged: OnMotionChanged);

    /// <summary>Identifies the <see cref="IsActive"/> property.</summary>
    public static readonly BindableProperty IsActiveProperty =
        BindableProperty.Create(nameof(IsActive), typeof(bool), typeof(ElephantMascotView), false, propertyChanged: OnMotionChanged);

    private const uint EntranceMilliseconds = 800;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(40);

    private readonly Stopwatch _clock = new();
    private IDispatcherTimer? _timer;
    private bool _isEntering;
    private bool _isEntrancePending;

    /// <summary>
    /// Initializes a new instance of the <see cref="ElephantMascotView"/> class.
    /// </summary>
    public ElephantMascotView()
    {
        Drawable = new ElephantDrawable(this);
    }

    /// <summary>Gets or sets the mood shown.</summary>
    public TamagotchiMood Mood
    {
        get => (TamagotchiMood)GetValue(MoodProperty);
        set => SetValue(MoodProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the elephant may move; off when the device reduces motion.</summary>
    public bool IsAnimated
    {
        get => (bool)GetValue(IsAnimatedProperty);
        set => SetValue(IsAnimatedProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the elephant is on stage; the idle motion only runs while active.</summary>
    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    /// <summary>Gets the seconds of the current motion, read by the drawing.</summary>
    internal double Seconds => _clock.Elapsed.TotalSeconds;

    /// <summary>Gets a value indicating whether the elephant is trotting in.</summary>
    internal bool IsEntering => _isEntering;

    /// <summary>Lets the elephant trot in from the right edge; without animations it simply appears.</summary>
    public async Task PlayEntranceAsync()
    {
        this.AbortAnimation("TranslateTo");
        UpdateMotion();
        if (!IsAnimated || !IsActive)
        {
            TranslationX = 0;
            return;
        }

        if (Width <= 0)
        {
            // Shown for the first time: trot in once the elephant has its size.
            _isEntrancePending = true;
            return;
        }

        _isEntering = true;
        UpdateMotion();
        TranslationX = Width + 24;
        await this.TranslateToAsync(0, 0, EntranceMilliseconds, Easing.CubicOut);
        _isEntering = false;
        _clock.Restart();
    }

    /// <inheritdoc />
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (_isEntrancePending && width > 0)
        {
            _isEntrancePending = false;
            _ = PlayEntranceAsync();
        }
    }

    /// <summary>Stops every motion, e.g. when the start page is left, so no frames are drawn in the background.</summary>
    public void Stop()
    {
        this.AbortAnimation("TranslateTo");
        TranslationX = 0;
        _isEntering = false;
        _isEntrancePending = false;
        StopTimer();
    }

    private static void OnMoodChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (ElephantMascotView)bindable;
        view._clock.Restart();
        view.Invalidate();
    }

    private static void OnMotionChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (ElephantMascotView)bindable;
        if (!view.IsActive || !view.IsAnimated)
        {
            view.Stop();
        }

        view.UpdateMotion();
        view.Invalidate();
    }

    private void UpdateMotion()
    {
        if (!IsActive || !IsAnimated)
        {
            return;
        }

        if (_timer is null && Dispatcher is { } dispatcher)
        {
            _timer = dispatcher.CreateTimer();
            _timer.Interval = FrameInterval;
            _timer.Tick += (_, _) => Invalidate();
        }

        if (_timer is { IsRunning: false })
        {
            _clock.Restart();
            _timer.Start();
        }
    }

    private void StopTimer()
    {
        _timer?.Stop();
        _clock.Reset();
    }

    /// <summary>Draws the elephant facing left in a design box of the art plus its safe margins, scaled to the view.</summary>
    private sealed class ElephantDrawable(ElephantMascotView view) : IDrawable
    {
        private static readonly Color Body = Color.FromArgb("#C3CEE4");
        private static readonly Color Shade = Color.FromArgb("#A7B5D2");
        private static readonly Color Outline = Color.FromArgb("#5F7097");
        private static readonly Color Ink = Color.FromArgb("#24324F");
        private static readonly Color EarInner = Color.FromArgb("#F2C4CE");
        private static readonly Color Cheek = Color.FromRgba(240, 128, 150, 150);
        private static readonly Color AngryCheek = Color.FromRgba(230, 90, 80, 150);
        private static readonly Color Heart = Color.FromArgb("#F06A8A");
        private static readonly Color Steam = Color.FromRgba(255, 255, 255, 210);
        private static readonly Color Sparkle = Color.FromArgb("#FFD166");

        public void Draw(ICanvas canvas, RectF bounds)
        {
            var scale = Math.Min(bounds.Width / ElephantGeometry.CanvasWidth, bounds.Height / ElephantGeometry.CanvasHeight);
            if (scale <= 0)
            {
                return;
            }

            var motion = ElephantMotion.For(view.Mood, view.IsAnimated && view.IsActive ? view.Seconds : 0, view.IsEntering);

            canvas.SaveState();
            canvas.Translate(bounds.Left + ((bounds.Width - (ElephantGeometry.CanvasWidth * scale)) / 2), bounds.Bottom - (ElephantGeometry.CanvasHeight * scale));
            canvas.Scale(scale, scale);
            canvas.Translate(ElephantGeometry.MarginLeft, ElephantGeometry.MarginTop);
            canvas.Translate(motion.ShiftX, motion.Lift);
            canvas.Rotate(motion.TiltDegrees, ElephantGeometry.Pivot.X, ElephantGeometry.Pivot.Y);

            canvas.StrokeColor = Outline;
            canvas.StrokeSize = 1.6f;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeLineJoin = LineJoin.Round;

            DrawTail(canvas);
            DrawLegs(canvas, motion.FrontLegLift);
            DrawFilled(canvas, Body, c => c.FillEllipse(30, 30, 60, 44), c => c.DrawEllipse(30, 30, 60, 44));
            var pose = view.Mood.PoseOf();
            DrawTrunk(canvas, pose, motion.TrunkSwing);
            DrawFilled(canvas, Body, c => c.FillCircle(34, 38, 20), c => c.DrawCircle(34, 38, 20));
            DrawEar(canvas, pose);
            DrawFace(canvas, pose);
            DrawAccent(canvas, pose, motion.AccentPhase);
            if (view.Mood == TamagotchiMood.Overjoyed)
            {
                DrawSparkles(canvas, motion.AccentPhase);
            }

            canvas.RestoreState();
        }

        private static void DrawFilled(ICanvas canvas, Color fill, Action<ICanvas> shape, Action<ICanvas> outline)
        {
            canvas.FillColor = fill;
            shape(canvas);
            outline(canvas);
        }

        private static void DrawTail(ICanvas canvas)
        {
            canvas.DrawLine(89, 50, 95, 60);
            canvas.FillColor = Outline;
            canvas.FillCircle(95.5f, 61, 1.8f);
        }

        private static void DrawLegs(ICanvas canvas, float frontLift)
        {
            foreach (var (x, lift, color) in new[] { (72f, 0f, Shade), (82f, 0f, Shade), (40f, frontLift, Body), (54f, 0f, Body) })
            {
                canvas.FillColor = color;
                canvas.FillRoundedRectangle(x - 5, 62 - lift, 10, 22, 4);
                canvas.DrawRoundedRectangle(x - 5, 62 - lift, 10, 22, 4);
            }
        }

        private static void DrawTrunk(ICanvas canvas, TamagotchiMood mood, float swing)
        {
            var path = new PathF(ElephantGeometry.TrunkStart.X, ElephantGeometry.TrunkStart.Y);
            foreach (var curve in ElephantGeometry.TrunkCurves(mood, swing))
            {
                path.CurveTo(curve.Control1.X, curve.Control1.Y, curve.Control2.X, curve.Control2.Y, curve.End.X, curve.End.Y);
            }

            canvas.StrokeSize = ElephantGeometry.TrunkOutlineSize;
            canvas.DrawPath(path);
            canvas.StrokeColor = Body;
            canvas.StrokeSize = 6.5f;
            canvas.DrawPath(path);
            canvas.StrokeColor = Outline;
            canvas.StrokeSize = 1.6f;
        }

        private static void DrawEar(ICanvas canvas, TamagotchiMood mood)
        {
            canvas.SaveState();

            // Sad ears hang down, the others stand out happily or crossly.
            canvas.Rotate(mood == TamagotchiMood.Sad ? 28 : -6, 46, 30);
            canvas.FillColor = Shade;
            canvas.FillEllipse(38, 24, 22, 28);
            canvas.DrawEllipse(38, 24, 22, 28);
            canvas.FillColor = EarInner;
            canvas.FillEllipse(43, 30, 12, 17);
            canvas.RestoreState();
        }

        private static void DrawFace(ICanvas canvas, TamagotchiMood mood)
        {
            canvas.StrokeColor = Ink;
            canvas.StrokeSize = 2.2f;
            switch (mood)
            {
                case TamagotchiMood.Happy:
                    // Smiling, closed eye and pink cheek.
                    canvas.DrawArc(25, 30, 9, 8, 20, 160, false, false);
                    canvas.FillColor = Cheek;
                    canvas.FillCircle(25, 45, 4);
                    break;
                case TamagotchiMood.Sad:
                    // Sleepy, half-closed eye with a lowered lid.
                    canvas.FillColor = Ink;
                    canvas.FillCircle(29, 37, 2.2f);
                    canvas.DrawLine(25, 34, 33, 35);
                    break;
                default:
                    // Furrowed comic brow and a puffed cheek.
                    canvas.FillColor = Ink;
                    canvas.FillCircle(29, 36, 2.4f);
                    canvas.DrawLine(23, 28, 34, 32);
                    canvas.FillColor = AngryCheek;
                    canvas.FillCircle(24, 45, 5);
                    break;
            }

            canvas.StrokeColor = Outline;
            canvas.StrokeSize = 1.6f;
        }

        private static void DrawAccent(ICanvas canvas, TamagotchiMood mood, float phase)
        {
            switch (mood)
            {
                case TamagotchiMood.Happy:
                    var heart = ElephantGeometry.HeartCenter(phase);
                    DrawHeart(canvas, heart.X, heart.Y, ElephantGeometry.HeartSize);
                    break;
                case TamagotchiMood.Sad:
                    canvas.FontColor = Outline;
                    foreach (var mark in ElephantGeometry.SleepMarks(phase))
                    {
                        canvas.FontSize = mark.FontSize;
                        canvas.DrawString("z", mark.Position.X, mark.Position.Y, HorizontalAlignment.Left);
                    }

                    break;
                default:
                    foreach (var puff in ElephantGeometry.SteamPuffs(phase))
                    {
                        canvas.FillColor = Steam.WithAlpha(0.35f + (0.5f * phase));
                        canvas.FillCircle(puff.Center.X, puff.Center.Y, puff.Radius);
                    }

                    break;
            }
        }

        /// <summary>
        /// A few small sparkles around the overjoyed elephant (issue #91); they twinkle gently with the accent phase and
        /// stand still at rest, so reduced motion shows them calmly.
        /// </summary>
        private static void DrawSparkles(ICanvas canvas, float phase)
        {
            var twinkle = 0.55f + (0.45f * Math.Abs((phase * 2) - 1));
            canvas.FillColor = Sparkle.WithAlpha((float)twinkle);
            foreach (var (x, y, size) in ElephantGeometry.Sparkles)
            {
                DrawSparkle(canvas, x, y, size);
            }
        }

        private static void DrawSparkle(ICanvas canvas, float x, float y, float size)
        {
            var path = new PathF();
            path.MoveTo(x, y - size);
            path.LineTo(x + (size * 0.3f), y - (size * 0.3f));
            path.LineTo(x + size, y);
            path.LineTo(x + (size * 0.3f), y + (size * 0.3f));
            path.LineTo(x, y + size);
            path.LineTo(x - (size * 0.3f), y + (size * 0.3f));
            path.LineTo(x - size, y);
            path.LineTo(x - (size * 0.3f), y - (size * 0.3f));
            path.Close();
            canvas.FillPath(path);
        }

        private static void DrawHeart(ICanvas canvas, float x, float y, float size)
        {
            var path = new PathF();
            path.MoveTo(x, y + size);
            path.CurveTo(x - (size * 1.6f), y, x - (size * 0.6f), y - (size * 1.1f), x, y - (size * 0.2f));
            path.CurveTo(x + (size * 0.6f), y - (size * 1.1f), x + (size * 1.6f), y, x, y + size);
            path.Close();
            canvas.FillColor = Heart;
            canvas.FillPath(path);
        }
    }
}
