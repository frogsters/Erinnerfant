using System.ComponentModel;
using System.Globalization;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Util;
using Android.Views;
using Android.Widget;
using AndroidX.Activity;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Theming;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Platform;
using Button = Android.Widget.Button;
using Color = Android.Graphics.Color;
using MauiColor = Microsoft.Maui.Graphics.Color;
using View = Android.Views.View;

namespace Erinnerfant.Platforms.Android.Services.Phone;

/// <summary>
/// The call screen of the own phone function (issue #97), driven by the <see cref="InCallViewModel"/>. Like the alarm screen
/// (issue #106) it is a plain Android screen in Erinnerfant's own task: it shows over the lock screen without unlocking it,
/// opens in the kiosk mode and needs neither the app shell nor the user lock. Colors and text sizes come from the app's
/// theme, so dark mode, high contrast and the chosen text size apply. The proximity sensor turns the display off at the ear.
/// </summary>
[Activity(
    Name = "at.erinnerfant.app.InCallActivity",
    Exported = false,
    Theme = "@android:style/Theme.DeviceDefault.NoActionBar",
    LaunchMode = LaunchMode.SingleTop,
    ExcludeFromRecents = true,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout)]
public sealed class InCallActivity : ComponentActivity
{
    private static readonly Color AnswerColor = Color.ParseColor("#1B7F3B");
    private static readonly string[] KeypadKeys = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "*", "0", "#"];

    private InCallViewModel? _viewModel;
    private Palette _palette = Palette.Fallback;
    private TextView? _status;
    private TextView? _caller;
    private TextView? _number;
    private TextView? _duration;
    private TextView? _error;
    private TextView? _digits;
    private GridLayout? _keypad;
    private LinearLayout? _ringingButtons;
    private LinearLayout? _callControls;
    private Button? _speaker;
    private Button? _mute;
    private Button? _keypadToggle;
    private Button? _resume;
    private PowerManager.WakeLock? _proximityLock;

    /// <summary>Creates the intent opening the call screen.</summary>
    internal static Intent CreateIntent(Context context) =>
        new Intent(context, typeof(InCallActivity))
            .AddFlags(ActivityFlags.NewTask | ActivityFlags.SingleTop | ActivityFlags.NoUserAction)!;

    /// <inheritdoc />
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetShowWhenLocked(true);
        SetTurnScreenOn(true);
        Window?.AddFlags(WindowManagerFlags.KeepScreenOn);
        OnBackPressedDispatcher.AddCallback(this, new BackWhileRinging(this));

        var services = IPlatformApplication.Current?.Services;
        _viewModel = services?.GetService<InCallViewModel>();
        if (_viewModel is null)
        {
            Finish();
            return;
        }

        _palette = Palette.FromTheme();
        SetContentView(BuildContent());
        _viewModel.PropertyChanged += OnViewModelChanged;
        _viewModel.CloseRequested += OnCloseRequested;
        CreateProximityLock();
    }

    /// <inheritdoc />
    protected override void OnStart()
    {
        base.OnStart();
        _viewModel?.Activate();
        Apply();
    }

    /// <inheritdoc />
    protected override void OnStop()
    {
        _viewModel?.Deactivate();
        ReleaseProximityLock();
        base.OnStop();
    }

    /// <inheritdoc />
    protected override void OnDestroy()
    {
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged -= OnViewModelChanged;
            _viewModel.CloseRequested -= OnCloseRequested;
            _viewModel.Deactivate();
        }

        ReleaseProximityLock();
        base.OnDestroy();
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e) => RunOnUiThread(Apply);

    private void OnCloseRequested(object? sender, EventArgs e) => RunOnUiThread(Finish);

    private View BuildContent()
    {
        var padding = Dp(24);
        var root = new LinearLayout(this) { Orientation = global::Android.Widget.Orientation.Vertical };
        root.SetPadding(padding, Dp(48), padding, padding);
        root.SetBackgroundColor(_palette.Background);
        root.SetFitsSystemWindows(true);

        _status = CreateLabel(_palette.FontBody, _palette.TextSecondary, TypefaceStyle.Normal);
        _caller = CreateLabel(_palette.FontHeadline * 1.4f, _palette.Text, TypefaceStyle.Bold);
        _number = CreateLabel(_palette.FontBody, _palette.TextSecondary, TypefaceStyle.Normal);
        _duration = CreateLabel(_palette.FontSubheadline, _palette.Text, TypefaceStyle.Normal);
        _error = CreateLabel(_palette.FontBody, _palette.Danger, TypefaceStyle.Bold);
        root.AddView(_status);
        root.AddView(_caller, WithTopMargin(Dp(8)));
        root.AddView(_number, WithTopMargin(Dp(4)));
        root.AddView(_duration, WithTopMargin(Dp(12)));
        root.AddView(_error, WithTopMargin(Dp(12)));

        // The middle takes the free space, so the large buttons sit within thumb reach at the bottom.
        var middle = new LinearLayout(this) { Orientation = global::Android.Widget.Orientation.Vertical };
        middle.SetGravity(GravityFlags.Center);
        _digits = CreateLabel(_palette.FontHeadline, _palette.Text, TypefaceStyle.Normal);
        middle.AddView(_digits);
        _keypad = BuildKeypad();
        middle.AddView(_keypad, WithTopMargin(Dp(8)));
        root.AddView(middle, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f));

        _ringingButtons = new LinearLayout(this) { Orientation = global::Android.Widget.Orientation.Horizontal };
        var reject = CreateButton(AppResources.InCallReject, _palette.Danger, _palette.OnDanger, Dp(120));
        reject.Click += (_, _) => _viewModel?.RejectCommand.Execute(null);
        var answer = CreateButton(AppResources.InCallAnswer, AnswerColor, Color.White, Dp(120));
        answer.Click += (_, _) => _viewModel?.AnswerCommand.Execute(null);
        _ringingButtons.AddView(reject, Weighted(0, Dp(8)));
        _ringingButtons.AddView(answer, Weighted(Dp(8), 0));
        root.AddView(_ringingButtons, FullWidth());

        _callControls = new LinearLayout(this) { Orientation = global::Android.Widget.Orientation.Vertical };
        var toggles = new LinearLayout(this) { Orientation = global::Android.Widget.Orientation.Horizontal };
        _speaker = CreateButton(AppResources.InCallSpeaker, _palette.Surface, _palette.Text, Dp(88));
        _speaker.Click += (_, _) => _viewModel?.ToggleSpeakerCommand.Execute(null);
        _mute = CreateButton(AppResources.InCallMute, _palette.Surface, _palette.Text, Dp(88));
        _mute.Click += (_, _) => _viewModel?.ToggleMuteCommand.Execute(null);
        _keypadToggle = CreateButton(AppResources.InCallKeypad, _palette.Surface, _palette.Text, Dp(88));
        _keypadToggle.Click += (_, _) => _viewModel?.ToggleKeypadCommand.Execute(null);
        toggles.AddView(_speaker, Weighted(0, Dp(6)));
        toggles.AddView(_mute, Weighted(Dp(6), Dp(6)));
        toggles.AddView(_keypadToggle, Weighted(Dp(6), 0));
        _callControls.AddView(toggles, FullWidth());

        _resume = CreateButton(AppResources.InCallResume, _palette.Primary, _palette.OnPrimary, Dp(88));
        _resume.Click += (_, _) => _viewModel?.ResumeCommand.Execute(null);
        _callControls.AddView(_resume, WithTopMargin(Dp(16)));

        var hangUp = CreateButton(AppResources.InCallHangUp, _palette.Danger, _palette.OnDanger, Dp(104));
        hangUp.Click += (_, _) => _viewModel?.HangUpCommand.Execute(null);
        _callControls.AddView(hangUp, WithTopMargin(Dp(16)));
        root.AddView(_callControls, FullWidth());

        return root;
    }

    private GridLayout BuildKeypad()
    {
        var grid = new GridLayout(this) { ColumnCount = 3 };
        foreach (var key in KeypadKeys)
        {
            var button = CreateButton(key, _palette.Surface, _palette.Text, Dp(72));
            button.SetTextSize(ComplexUnitType.Sp, _palette.FontHeadline);
            button.Click += (_, _) => _viewModel?.SendToneCommand.Execute(key);
            var cell = new GridLayout.LayoutParams(GridLayout.InvokeSpec(GridLayout.Undefined, 1f), GridLayout.InvokeSpec(GridLayout.Undefined, 1f))
            {
                Width = 0
            };
            cell.SetMargins(Dp(4), Dp(4), Dp(4), Dp(4));
            grid.AddView(button, cell);
        }

        return grid;
    }

    private void Apply()
    {
        if (_viewModel is not { } vm || _caller is null)
        {
            return;
        }

        _status!.Text = vm.StatusText;
        _caller.Text = vm.CallerName;
        _number!.Text = vm.NumberText;
        _number.Visibility = vm.HasNumberText ? ViewStates.Visible : ViewStates.Gone;
        _duration!.Text = vm.DurationText;
        _duration.Visibility = vm.HasDuration ? ViewStates.Visible : ViewStates.Invisible;
        _error!.Text = vm.ErrorMessage;
        _error.Visibility = vm.HasError ? ViewStates.Visible : ViewStates.Gone;
        _digits!.Text = vm.KeypadDigits;
        _digits.Visibility = vm.IsKeypadVisible ? ViewStates.Visible : ViewStates.Gone;
        _keypad!.Visibility = vm.IsKeypadVisible ? ViewStates.Visible : ViewStates.Gone;
        _ringingButtons!.Visibility = vm.IsRinging ? ViewStates.Visible : ViewStates.Gone;
        _callControls!.Visibility = vm.ShowsCallControls ? ViewStates.Visible : ViewStates.Gone;
        _resume!.Visibility = vm.IsHolding ? ViewStates.Visible : ViewStates.Gone;
        ApplyToggle(_speaker!, AppResources.InCallSpeaker, vm.IsSpeakerOn);
        ApplyToggle(_mute!, AppResources.InCallMute, vm.IsMuted);
        ApplyToggle(_keypadToggle!, AppResources.InCallKeypad, vm.IsKeypadVisible);

        // At the ear the display turns off, unless the loudspeaker or the keypad is in use.
        if (vm.ShowsCallControls && !vm.IsSpeakerOn && !vm.IsKeypadVisible)
        {
            AcquireProximityLock();
        }
        else
        {
            ReleaseProximityLock();
        }
    }

    private void ApplyToggle(Button button, string caption, bool isOn)
    {
        var fill = isOn ? _palette.Primary : _palette.Surface;
        button.Background = CreateShape(fill, outlined: !isOn);
        button.SetTextColor(isOn ? _palette.OnPrimary : _palette.Text);
        button.ContentDescription = string.Format(
            CultureInfo.CurrentCulture,
            isOn ? AppResources.InCallToggleOnFormat : AppResources.InCallToggleOffFormat,
            caption);
    }

    private TextView CreateLabel(float sizeSp, Color color, TypefaceStyle style)
    {
        var label = new TextView(this) { Gravity = GravityFlags.Center };
        label.SetTextColor(color);
        label.SetTextSize(ComplexUnitType.Sp, sizeSp);
        label.SetTypeface(Typeface.Default, style);
        return label;
    }

    private Button CreateButton(string text, Color fill, Color textColor, int minHeight)
    {
        var button = new Button(this) { Text = text, Background = CreateShape(fill, outlined: fill == _palette.Surface) };
        button.SetAllCaps(false);
        button.SetTextColor(textColor);
        button.SetTextSize(ComplexUnitType.Sp, _palette.FontButton);
        button.SetTypeface(Typeface.Default, TypefaceStyle.Bold);
        button.SetMinHeight(minHeight);
        button.SetMinimumHeight(minHeight);
        return button;
    }

    private GradientDrawable CreateShape(Color fill, bool outlined)
    {
        var shape = new GradientDrawable();
        shape.SetCornerRadius(Dp(28));
        shape.SetColor(fill);
        if (outlined)
        {
            shape.SetStroke(Dp(2), _palette.Stroke);
        }

        return shape;
    }

    private static LinearLayout.LayoutParams FullWidth() =>
        new(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);

    private static LinearLayout.LayoutParams WithTopMargin(int topMargin) =>
        new(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { TopMargin = topMargin };

    private static LinearLayout.LayoutParams Weighted(int leftMargin, int rightMargin) =>
        new(0, ViewGroup.LayoutParams.WrapContent, 1f) { LeftMargin = leftMargin, RightMargin = rightMargin };

    private int Dp(float value) =>
        (int)TypedValue.ApplyDimension(ComplexUnitType.Dip, value, Resources?.DisplayMetrics);

    private void CreateProximityLock()
    {
        try
        {
            if (GetSystemService(PowerService) is PowerManager power && power.IsWakeLockLevelSupported((int)WakeLockFlags.ProximityScreenOff))
            {
                _proximityLock = power.NewWakeLock(WakeLockFlags.ProximityScreenOff, "erinnerfant:incall");
                _proximityLock?.SetReferenceCounted(false);
            }
        }
        catch (Java.Lang.Exception ex)
        {
            Log().LogWarning(ex, "The proximity sensor is not available for the call screen");
        }
    }

    private void AcquireProximityLock()
    {
        if (_proximityLock is { IsHeld: false } wakeLock)
        {
            wakeLock.Acquire();
        }
    }

    private void ReleaseProximityLock()
    {
        if (_proximityLock is { IsHeld: true } wakeLock)
        {
            wakeLock.Release();
        }
    }

    private static ILogger Log() =>
        (ILogger?)IPlatformApplication.Current?.Services.GetService<ILogger<InCallActivity>>()
            ?? Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

    /// <summary>Back leaves the screen while a call runs, which goes on; a ringing call has to be answered or rejected.</summary>
    private sealed class BackWhileRinging : OnBackPressedCallback
    {
        private readonly InCallActivity _activity;

        public BackWhileRinging(InCallActivity activity)
            : base(true)
        {
            _activity = activity;
        }

        public override void HandleOnBackPressed()
        {
            if (_activity._viewModel?.IsRinging != true)
            {
                _activity.Finish();
            }
        }
    }

    /// <summary>The colors and text sizes of the app's current theme, read from the MAUI resources.</summary>
    private sealed record Palette(
        Color Background,
        Color Surface,
        Color Stroke,
        Color Text,
        Color TextSecondary,
        Color Primary,
        Color OnPrimary,
        Color Danger,
        Color OnDanger,
        float FontBody,
        float FontSubheadline,
        float FontHeadline,
        float FontButton)
    {
        public static Palette Fallback { get; } = new(
            Color.ParseColor("#0B1F3F"),
            Color.ParseColor("#16305A"),
            Color.ParseColor("#8DB6F5"),
            Color.White,
            Color.ParseColor("#D6E2F5"),
            Color.ParseColor("#8DB6F5"),
            Color.ParseColor("#0B1F3F"),
            Color.ParseColor("#C62828"),
            Color.White,
            20,
            24,
            30,
            24);

        public static Palette FromTheme()
        {
            var resources = Microsoft.Maui.Controls.Application.Current?.Resources;
            if (resources is null)
            {
                return Fallback;
            }

            Color ColorOf(string key, Color fallback) =>
                resources.TryGetValue(key, out var value) && value is MauiColor color ? color.ToPlatform() : fallback;

            float SizeOf(string key, float fallback) =>
                resources.TryGetValue(key, out var value) && value is double size && size > 0 ? (float)size : fallback;

            return new Palette(
                ColorOf(ThemeColorKeys.PageBackground, Fallback.Background),
                ColorOf(ThemeColorKeys.Surface, Fallback.Surface),
                ColorOf(ThemeColorKeys.InputStroke, Fallback.Stroke),
                ColorOf(ThemeColorKeys.TextPrimary, Fallback.Text),
                ColorOf(ThemeColorKeys.TextSecondary, Fallback.TextSecondary),
                ColorOf(ThemeColorKeys.Primary, Fallback.Primary),
                ColorOf(ThemeColorKeys.OnPrimary, Fallback.OnPrimary),
                ColorOf(ThemeColorKeys.Emergency, Fallback.Danger),
                ColorOf(ThemeColorKeys.OnEmergency, Fallback.OnDanger),
                SizeOf("FontSizeBody", Fallback.FontBody),
                SizeOf("FontSizeSubheadline", Fallback.FontSubheadline),
                SizeOf("FontSizeHeadline", Fallback.FontHeadline),
                SizeOf("FontSizeButton", Fallback.FontButton));
        }
    }
}
