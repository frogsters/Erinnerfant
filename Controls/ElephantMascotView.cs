using System.Diagnostics;
using Erinnerfant.Services.Gamification;

namespace Erinnerfant.Controls;

/// <summary>
/// The Erinnerfant elephant in the start page header (issue #31), drawn as vector art with a pose for each mood. It
/// trots in from the right when the start page appears and then moves calmly in its mood: a cheerful bounce when happy,
/// a slow sigh when sad and a short comic stomp when grumpy. Without animations it simply rests in its pose.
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

    /// <summary>Draws the elephant facing left in a 100 × 90 design box scaled to the view.</summary>
    private sealed class ElephantDrawable(ElephantMascotView view) : IDrawable
    {
        private const float DesignWidth = 100;
        private const float DesignHeight = 90;

        private static readonly Color Body = Color.FromArgb("#C3CEE4");
        private static readonly Color Shade = Color.FromArgb("#A7B5D2");
        private static readonly Color Outline = Color.FromArgb("#5F7097");
        private static readonly Color Ink = Color.FromArgb("#24324F");
        private static readonly Color EarInner = Color.FromArgb("#F2C4CE");
        private static readonly Color Cheek = Color.FromRgba(240, 128, 150, 150);
        private static readonly Color AngryCheek = Color.FromRgba(230, 90, 80, 150);
        private static readonly Color Heart = Color.FromArgb("#F06A8A");
        private static readonly Color Steam = Color.FromRgba(255, 255, 255, 210);

        public void Draw(ICanvas canvas, RectF bounds)
        {
            var scale = Math.Min(bounds.Width / DesignWidth, bounds.Height / DesignHeight);
            if (scale <= 0)
            {
                return;
            }

            var motion = Motion.For(view.Mood, view.IsAnimated && view.IsActive ? view.Seconds : 0, view.IsEntering);

            canvas.SaveState();
            canvas.Translate(bounds.Left + ((bounds.Width - (DesignWidth * scale)) / 2), bounds.Bottom - (DesignHeight * scale));
            canvas.Scale(scale, scale);
            canvas.Translate(motion.ShiftX, motion.Lift);
            canvas.Rotate(motion.TiltDegrees, 60, 84);

            canvas.StrokeColor = Outline;
            canvas.StrokeSize = 1.6f;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeLineJoin = LineJoin.Round;

            DrawTail(canvas);
            DrawLegs(canvas, motion.FrontLegLift);
            DrawFilled(canvas, Body, c => c.FillEllipse(30, 30, 60, 44), c => c.DrawEllipse(30, 30, 60, 44));
            DrawTrunk(canvas, view.Mood, motion.TrunkSwing);
            DrawFilled(canvas, Body, c => c.FillCircle(34, 38, 20), c => c.DrawCircle(34, 38, 20));
            DrawEar(canvas, view.Mood);
            DrawFace(canvas, view.Mood);
            DrawAccent(canvas, view.Mood, motion.AccentPhase);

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
            var path = new PathF();
            path.MoveTo(20, 44);
            switch (mood)
            {
                case TamagotchiMood.Happy:
                    // Lifted, curling trunk.
                    path.CurveTo(8, 44, 4 + swing, 34, 6 + swing, 24);
                    path.CurveTo(7 + swing, 18, 14 + swing, 18, 13 + swing, 24);
                    break;
                case TamagotchiMood.Sad:
                    path.CurveTo(12, 50, 10 + swing, 62, 14 + swing, 74);
                    break;
                default:
                    path.CurveTo(10, 48, 5 + swing, 52, 4 + swing, 60);
                    break;
            }

            canvas.StrokeSize = 9.5f;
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
                    DrawHeart(canvas, 12, 8 - (phase * 3), 5);
                    break;
                case TamagotchiMood.Sad:
                    canvas.FontColor = Outline;
                    canvas.FontSize = 11;
                    canvas.DrawString("z", 48, 6 - (phase * 2), HorizontalAlignment.Left);
                    canvas.FontSize = 8;
                    canvas.DrawString("z", 56, 1 - (phase * 2), HorizontalAlignment.Left);
                    break;
                default:
                    canvas.FillColor = Steam.WithAlpha(0.35f + (0.5f * phase));
                    canvas.FillCircle(50, 16 - (phase * 2), 4);
                    canvas.FillCircle(56, 13 - (phase * 3), 3);
                    canvas.FillCircle(61, 9 - (phase * 4), 2.2f);
                    break;
            }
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

    /// <summary>The offsets of one frame, in design units; all zero at rest.</summary>
    private readonly record struct Motion(float ShiftX, float Lift, float TiltDegrees, float FrontLegLift, float TrunkSwing, float AccentPhase)
    {
        private static readonly Motion Rest = new(0, 0, 0, 0, 0, 0.5f);

        public static Motion For(TamagotchiMood mood, double seconds, bool isEntering)
        {
            if (isEntering)
            {
                // A light trot while arriving.
                var step = (float)Math.Abs(Math.Sin(seconds * Math.PI * 5));
                return Rest with { Lift = -step * 3, FrontLegLift = step * 4 };
            }

            if (seconds <= 0)
            {
                return Rest;
            }

            switch (mood)
            {
                case TamagotchiMood.Happy:
                    {
                        // Gentle dance: a small bounce with a sway, about one step per 1.2 seconds.
                        var beat = Math.Sin(seconds * Math.PI / 0.6);
                        return new Motion(0, -(float)Math.Abs(beat) * 4, (float)beat * 4, (float)Math.Max(0, beat) * 3, (float)beat * 2, (float)((Math.Sin(seconds * 2) + 1) / 2));
                    }

                case TamagotchiMood.Sad:
                    {
                        // Slow sigh and sway over four seconds.
                        var breath = Math.Sin(seconds * Math.PI / 2);
                        return new Motion(0, (float)breath * 1.2f, (float)breath * 1.5f, 0, (float)breath * 1.5f, (float)((seconds % 4) / 4));
                    }

                default:
                    {
                        // A short comic stomp at the start of every three seconds, then rest.
                        var cycle = seconds % 3;
                        if (cycle > 0.8)
                        {
                            return Rest with { AccentPhase = (float)((cycle - 0.8) / 2.2) };
                        }

                        var stomp = (float)Math.Abs(Math.Sin(cycle * Math.PI / 0.4));
                        return new Motion((float)Math.Sin(cycle * 30) * 0.8f, 0, 0, stomp * 6, 0, 0);
                    }
            }
        }
    }
}
