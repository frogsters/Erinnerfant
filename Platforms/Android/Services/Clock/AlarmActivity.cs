using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Media;
using Android.OS;
using Android.Util;
using Android.Views;
using Android.Widget;
using AndroidX.Activity;
using Erinnerfant.Resources.Strings;
using Microsoft.Extensions.Logging;
using Button = Android.Widget.Button;
using Color = Android.Graphics.Color;
using View = Android.Views.View;

namespace Erinnerfant.Platforms.Android.Services.Clock;

/// <summary>
/// The full-screen ringing alarm (issue #106): the time and two large buttons, "Ausschalten" and "Schlummern". It shows
/// over the lock screen without unlocking it and lives in Erinnerfant's own task, so it also opens in the kiosk mode.
/// It is a plain Android screen, so it needs neither the app shell nor the user lock, and back does not close it.
/// </summary>
[Activity(
    Name = "at.erinnerfant.app.AlarmActivity",
    Exported = false,
    Theme = "@android:style/Theme.DeviceDefault.NoActionBar",
    LaunchMode = LaunchMode.SingleTop,
    ExcludeFromRecents = true)]
public sealed class AlarmActivity : ComponentActivity
{
    private const string TimeTextExtra = "at.erinnerfant.app.extra.ALARM_TIME";

    private static readonly Color Background = Color.ParseColor("#0B1F3F");
    private static readonly Color Foreground = Color.White;
    private static readonly Color Accent = Color.ParseColor("#8DB6F5");

    private readonly Handler _handler = new(Looper.MainLooper!);
    private IReadOnlyList<Guid> _alarmIds = [];
    private TextView? _timeLabel;
    private Ringtone? _fallbackTone;
    private bool _answered;

    /// <summary>Creates the intent opening the alarm screen for the given alarms.</summary>
    internal static Intent CreateIntent(Context context, IReadOnlyList<Guid> alarmIds, string timeText) =>
        AlarmReceiver.WithAlarmIds(new Intent(context, typeof(AlarmActivity)), alarmIds)
            .PutExtra(TimeTextExtra, timeText)!
            .AddFlags(ActivityFlags.NewTask | ActivityFlags.SingleTop | ActivityFlags.NoUserAction)!;

    /// <inheritdoc />
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetShowWhenLocked(true);
        SetTurnScreenOn(true);
        Window?.AddFlags(WindowManagerFlags.KeepScreenOn);
        OnBackPressedDispatcher.AddCallback(this, new IgnoreBack());

        SetContentView(BuildContent());
        Apply(Intent);
        AlarmRinging.Stopped += OnRingingStopped;

        // Without notifications the alarm channel cannot sound, so this screen plays the tone itself.
        if (!AndroidNotificationPermission.CanNotify(this))
        {
            StartFallbackTone();
        }

        _handler.PostDelayed(() => Answer(snooze: false), (long)AlarmRinging.RingDuration.TotalMilliseconds);
    }

    /// <inheritdoc />
    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        Apply(intent);
    }

    /// <inheritdoc />
    protected override void OnDestroy()
    {
        AlarmRinging.Stopped -= OnRingingStopped;
        _handler.RemoveCallbacksAndMessages(null);
        StopFallbackTone();
        base.OnDestroy();
    }

    private void Apply(Intent? intent)
    {
        _alarmIds = AlarmReceiver.ReadAlarmIds(intent);
        if (_timeLabel is not null)
        {
            _timeLabel.Text = intent?.GetStringExtra(TimeTextExtra) ?? string.Empty;
        }
    }

    private View BuildContent()
    {
        var padding = Dp(24);
        var layout = new LinearLayout(this) { Orientation = global::Android.Widget.Orientation.Vertical };
        layout.SetGravity(GravityFlags.Center);
        layout.SetPadding(padding, padding, padding, padding);
        layout.SetBackgroundColor(Background);

        layout.AddView(CreateLabel(AppResources.AlarmRingingTitle, 32, TypefaceStyle.Normal));
        _timeLabel = CreateLabel(string.Empty, 96, TypefaceStyle.Bold);
        layout.AddView(_timeLabel);

        var dismiss = CreateButton(AppResources.AlarmDismiss, Accent, Background, filled: true, Dp(120));
        dismiss.Click += (_, _) => Answer(snooze: false);
        var snooze = CreateButton(
            string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResources.AlarmSnoozeFormat, (int)Erinnerfant.Services.Clock.AlarmService.SnoozeDuration.TotalMinutes),
            Background,
            Foreground,
            filled: false,
            Dp(96));
        snooze.Click += (_, _) => Answer(snooze: true);

        layout.AddView(dismiss, ButtonLayout(Dp(48)));
        layout.AddView(snooze, ButtonLayout(Dp(24)));
        return layout;
    }

    private TextView CreateLabel(string text, float sizeSp, TypefaceStyle style)
    {
        var label = new TextView(this) { Text = text, Gravity = GravityFlags.Center };
        label.SetTextColor(Foreground);
        label.SetTextSize(ComplexUnitType.Sp, sizeSp);
        label.SetTypeface(Typeface.Default, style);
        return label;
    }

    private Button CreateButton(string text, Color fill, Color textColor, bool filled, int minHeight)
    {
        var shape = new GradientDrawable();
        shape.SetCornerRadius(Dp(28));
        shape.SetColor(fill);
        if (!filled)
        {
            shape.SetStroke(Dp(3), Foreground);
        }

        var button = new Button(this) { Text = text, Background = shape };
        button.SetAllCaps(false);
        button.SetTextColor(textColor);
        button.SetTextSize(ComplexUnitType.Sp, 30);
        button.SetMinHeight(minHeight);
        button.SetMinimumHeight(minHeight);
        return button;
    }

    private static LinearLayout.LayoutParams ButtonLayout(int topMargin) =>
        new(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { TopMargin = topMargin };

    private int Dp(float value) =>
        (int)TypedValue.ApplyDimension(ComplexUnitType.Dip, value, Resources?.DisplayMetrics);

    private void Answer(bool snooze)
    {
        if (_answered)
        {
            return;
        }

        _answered = true;
        StopFallbackTone();
        var context = ApplicationContext ?? this;
        _ = AnswerAsync(context, _alarmIds, snooze);
        Finish();
    }

    private static async Task AnswerAsync(Context context, IReadOnlyList<Guid> alarmIds, bool snooze)
    {
        try
        {
            await AlarmReceiver.AnswerAsync(context, alarmIds, snooze).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            IPlatformApplication.Current?.Services.GetService<ILogger<AlarmActivity>>()?.LogError(ex, "Answering the alarm failed");
        }
    }

    private void OnRingingStopped(object? sender, EventArgs e) => RunOnUiThread(() =>
    {
        _answered = true;
        StopFallbackTone();
        Finish();
    });

    private void StartFallbackTone()
    {
        try
        {
            _fallbackTone = AlarmRinging.ToneUri is { } uri ? RingtoneManager.GetRingtone(this, uri) : null;
            if (_fallbackTone is not null)
            {
                _fallbackTone.AudioAttributes = AlarmRinging.ToneAttributes;
                _fallbackTone.Looping = true;
                _fallbackTone.Play();
            }
        }
        catch (Java.Lang.Exception ex)
        {
            IPlatformApplication.Current?.Services.GetService<ILogger<AlarmActivity>>()?.LogWarning(ex, "Playing the alarm tone failed");
        }
    }

    private void StopFallbackTone()
    {
        _fallbackTone?.Stop();
        _fallbackTone?.Dispose();
        _fallbackTone = null;
    }

    /// <summary>Keeps the alarm on screen until it is answered.</summary>
    private sealed class IgnoreBack() : OnBackPressedCallback(true)
    {
        public override void HandleOnBackPressed()
        {
        }
    }
}
