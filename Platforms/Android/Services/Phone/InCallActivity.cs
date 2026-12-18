using System.ComponentModel;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Text;
using Android.Util;
using Android.Views;
using Android.Widget;
using AndroidX.Activity;
using AndroidX.Core.View;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Phone;
using Erinnerfant.Services.Theming;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Platform;
using Button = Android.Widget.Button;
using Color = Android.Graphics.Color;
using MauiColor = Microsoft.Maui.Graphics.Color;
using Uri = Android.Net.Uri;
using View = Android.Views.View;

namespace Erinnerfant.Platforms.Android.Services.Phone;

/// <summary>
/// The One UI-inspired call screen of the own phone function (issues #97, #134), driven by <see cref="InCallViewModel"/>.
/// Follows the app's light/dark theme and contrast palette (never forces dark in light mode), separates the reading zone
/// (avatar, caller name, number, status/timer) at the top from the controls at the bottom, respects
/// <see cref="ButtonPresentation"/>, keeps answer/hang-up round icon buttons with a short label underneath, and opens
/// the keypad as a compact bottom sheet that leaves caller info visible and closes without ending the call.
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
    private static readonly string[] KeypadKeys = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "*", "0", "#"];
    private static readonly Color[] AvatarPalette =
    [
        Color.ParseColor("#2F6B8F"),
        Color.ParseColor("#3E7B58"),
        Color.ParseColor("#7A5C8D"),
        Color.ParseColor("#8C5A3C"),
        Color.ParseColor("#4B6B7C"),
        Color.ParseColor("#6B6E3B")
    ];

    private InCallViewModel? _viewModel;
    private Palette _palette = Palette.Fallback;
    private Typeface? _iconFont;

    // Top reading zone
    private FrameLayout? _avatarFrame;
    private ImageView? _avatarImage;
    private TextView? _avatarFallback;
    private string? _loadedPhotoUri;
    private TextView? _caller;
    private TextView? _number;
    private TextView? _statusLine;
    private TextView? _error;
    private TextView? _digits;

    // Bottom action zones
    private LinearLayout? _ringingButtons;
    private LinearLayout? _callControls;
    private GridLayout? _toggleGrid;
    private Button? _resume;
    private ToggleControl? _speakerToggle;
    private ToggleControl? _muteToggle;
    private ToggleControl? _keypadToggle;
    private ButtonPresentation? _builtPresentation;
    private int _builtToggleColumns;

    // Compact keypad bottom sheet
    private LinearLayout? _keypadSheet;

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
        OnBackPressedDispatcher.AddCallback(this, new CallScreenBackHandler(this));

        var services = IPlatformApplication.Current?.Services;
        _viewModel = services?.GetService<InCallViewModel>();
        if (_viewModel is null)
        {
            Finish();
            return;
        }

        _iconFont = LoadIconFont();
        _palette = Palette.FromTheme();
        ApplySystemBarColors();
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
        var root = new FrameLayout(this);
        root.SetBackgroundColor(_palette.Background);
        root.SetFitsSystemWindows(true);

        // Main vertical layout: reading zone top, thumb-reach controls bottom.
        var main = new LinearLayout(this) { Orientation = global::Android.Widget.Orientation.Vertical };
        main.SetPadding(Dp(24), Dp(36), Dp(24), Dp(28));

        main.AddView(BuildReadingZone(), FullWidth());
        main.AddView(new View(this), new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f));

        // Ringing controls: two 80 dp round icon buttons with short labels underneath (always shown).
        _ringingButtons = new LinearLayout(this) { Orientation = global::Android.Widget.Orientation.Horizontal };
        _ringingButtons.SetGravity(GravityFlags.CenterHorizontal);
        var reject = BuildRoundActionButton(Icons.CallEnd, AppResources.InCallReject, _palette.Danger, _palette.OnDanger, 80, () => _viewModel?.RejectCommand.Execute(null));
        var answer = BuildRoundActionButton(Icons.Call, AppResources.InCallAnswer, _palette.AnswerGreen, _palette.OnAnswerGreen, 80, () => _viewModel?.AnswerCommand.Execute(null));
        _ringingButtons.AddView(reject, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f));
        _ringingButtons.AddView(answer, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f));
        main.AddView(_ringingButtons, FullWidth());

        // Active call controls: toggle grid (respects ButtonPresentation + wrapping) + optional Resume + round red HangUp.
        _callControls = new LinearLayout(this) { Orientation = global::Android.Widget.Orientation.Vertical };
        _callControls.SetGravity(GravityFlags.CenterHorizontal);

        _toggleGrid = new GridLayout(this);
        _callControls.AddView(_toggleGrid, FullWidth());

        _resume = BuildPillButton(AppResources.InCallResume, _palette.Primary, _palette.OnPrimary, false);
        _resume.Click += (_, _) => _viewModel?.ResumeCommand.Execute(null);
        _callControls.AddView(_resume, WithTopMargin(Dp(16)));

        var hangUp = BuildRoundActionButton(Icons.CallEnd, AppResources.InCallHangUp, _palette.Danger, _palette.OnDanger, 80, () => _viewModel?.HangUpCommand.Execute(null));
        var hangUpParams = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent)
        {
            TopMargin = Dp(24),
            Gravity = GravityFlags.CenterHorizontal
        };
        _callControls.AddView(hangUp, hangUpParams);
        main.AddView(_callControls, FullWidth());

        root.AddView(main, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));

        // Compact keypad bottom sheet: overlays ONLY the bottom controls; reading zone + typed digits stay visible above.
        _keypadSheet = BuildKeypadSheet();
        var sheetParams = new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent, GravityFlags.Bottom);
        root.AddView(_keypadSheet, sheetParams);

        return root;
    }

    private View BuildReadingZone()
    {
        var zone = new LinearLayout(this) { Orientation = global::Android.Widget.Orientation.Vertical };
        zone.SetGravity(GravityFlags.CenterHorizontal);

        var avatarPx = Dp(96);
        _avatarFrame = new FrameLayout(this)
        {
            ClipToOutline = true,
            OutlineProvider = new CircleOutlineProvider(),
            ImportantForAccessibility = ImportantForAccessibility.NoHideDescendants
        };
        _avatarFrame.Background = RoundRect(_palette.SurfaceVariant, avatarPx / 2f, _palette.Stroke);

        _avatarFallback = new TextView(this) { Gravity = GravityFlags.Center };
        _avatarFallback.SetTextColor(Color.White);
        _avatarFrame.AddView(_avatarFallback, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));

        _avatarImage = new ImageView(this);
        _avatarImage.SetScaleType(ImageView.ScaleType.CenterCrop);
        _avatarImage.Visibility = ViewStates.Gone;
        _avatarFrame.AddView(_avatarImage, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));

        var avatarParams = new LinearLayout.LayoutParams(avatarPx, avatarPx) { Gravity = GravityFlags.CenterHorizontal };
        zone.AddView(_avatarFrame, avatarParams);

        _caller = CreateLabel(_palette.FontHeadline, _palette.Text, TypefaceStyle.Bold);
        _caller.SetSingleLine(false);
        _caller.Ellipsize = null;
        zone.AddView(_caller, WithTopMargin(Dp(16)));

        _number = CreateLabel(_palette.FontBody, _palette.TextSecondary, TypefaceStyle.Normal);
        zone.AddView(_number, WithTopMargin(Dp(4)));

        _statusLine = CreateLabel(_palette.FontSubheadline, _palette.TextSecondary, TypefaceStyle.Normal);
        zone.AddView(_statusLine, WithTopMargin(Dp(8)));

        _error = CreateLabel(_palette.FontBody, _palette.Danger, TypefaceStyle.Bold);
        zone.AddView(_error, WithTopMargin(Dp(8)));

        _digits = CreateLabel(_palette.FontHeadline, _palette.Primary, TypefaceStyle.Bold);
        zone.AddView(_digits, WithTopMargin(Dp(10)));

        return zone;
    }

    private LinearLayout BuildKeypadSheet()
    {
        var sheet = new LinearLayout(this) { Orientation = global::Android.Widget.Orientation.Vertical };
        sheet.SetGravity(GravityFlags.CenterHorizontal);
        sheet.SetPadding(Dp(20), Dp(10), Dp(20), Dp(20));
        sheet.Background = TopRoundedRect(_palette.Surface, Dp(28), _palette.Stroke);
        sheet.Elevation = Dp(10);
        sheet.Clickable = true; // Prevent taps on the sheet from passing through to buttons behind it.
        sheet.SetOnTouchListener(new SwipeDownToCloseListener(Dp(48), () => _viewModel?.CloseKeypadCommand.Execute(null)));

        // Subtle drag handle
        var handle = new View(this) { ImportantForAccessibility = ImportantForAccessibility.No };
        handle.Background = RoundRect(_palette.Stroke, Dp(2), null);
        var handleParams = new LinearLayout.LayoutParams(Dp(40), Dp(4))
        {
            Gravity = GravityFlags.CenterHorizontal,
            BottomMargin = Dp(12)
        };
        sheet.AddView(handle, handleParams);

        // Compact 3x4 keypad grid with 56 dp round keys and 8 dp gaps
        var grid = new GridLayout(this) { ColumnCount = 3 };
        var keyPx = Dp(56);
        var gapPx = Dp(8);
        foreach (var key in KeypadKeys)
        {
            var button = new Button(this)
            {
                Text = key,
                Gravity = GravityFlags.Center,
                ContentDescription = key
            };
            button.SetAllCaps(false);
            button.SetAllCaps(false);
        button.SetTextSize(ComplexUnitType.Sp, Math.Min(26f, _palette.FontSubheadline));
            button.SetTextColor(_palette.Text);
            button.SetTypeface(Typeface.DefaultBold, TypefaceStyle.Bold);
            button.SetPadding(0, 0, 0, 0);
            button.Background = RoundRect(_palette.SurfaceVariant, keyPx / 2f, _palette.Stroke);
            button.Click += (_, _) => _viewModel?.SendToneCommand.Execute(key);

            var cell = new GridLayout.LayoutParams
            {
                Width = keyPx,
                Height = keyPx
            };
            cell.SetMargins(gapPx, gapPx / 2, gapPx, gapPx / 2);
            grid.AddView(button, cell);
        }

        var gridParams = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent)
        {
            Gravity = GravityFlags.CenterHorizontal
        };
        sheet.AddView(grid, gridParams);

        // Explicit "Schließen" button — closes ONLY the keypad sheet, never ends the call.
        var close = BuildPillButton(AppResources.InCallKeypadClose, _palette.SurfaceVariant, _palette.Text, true);
        close.Click += (_, _) => _viewModel?.CloseKeypadCommand.Execute(null);
        sheet.AddView(close, WithTopMargin(Dp(12)));

        sheet.Visibility = ViewStates.Gone;
        return sheet;
    }

    private void RebuildToggleGrid(ButtonPresentation presentation, int columns)
    {
        if (_toggleGrid is null)
        {
            return;
        }

        _toggleGrid.RemoveAllViews();
        _toggleGrid.ColumnCount = columns;
        _builtPresentation = presentation;
        _builtToggleColumns = columns;

        _speakerToggle = BuildToggleControl(Icons.VolumeUp, AppResources.InCallSpeaker, presentation, () => _viewModel?.ToggleSpeakerCommand.Execute(null));
        _muteToggle = BuildToggleControl(Icons.MicOff, AppResources.InCallMute, presentation, () => _viewModel?.ToggleMuteCommand.Execute(null));
        _keypadToggle = BuildToggleControl(Icons.Dialpad, AppResources.InCallKeypadLabel, presentation, () => _viewModel?.ToggleKeypadCommand.Execute(null));

        var items = new[] { _speakerToggle.Root, _muteToggle.Root, _keypadToggle.Root };
        var margin = Dp(6);
        for (var i = 0; i < items.Length; i++)
        {
            var lp = new GridLayout.LayoutParams(
                GridLayout.InvokeSpec(i / columns),
                GridLayout.InvokeSpec(i % columns, 1f))
            {
                Width = 0,
                Height = ViewGroup.LayoutParams.WrapContent
            };
            lp.SetMargins(margin, margin, margin, margin);
            _toggleGrid.AddView(items[i], lp);
        }
    }

    private ToggleControl BuildToggleControl(string icon, string label, ButtonPresentation presentation, Action onClick)
    {
        if (presentation == ButtonPresentation.TextOnly)
        {
            var btn = BuildPillButton(label, _palette.SurfaceVariant, _palette.Text, true);
            btn.Click += (_, _) => onClick();
            return new ToggleControl(btn, btn, null, btn, presentation);
        }

        var container = new LinearLayout(this)
        {
            Orientation = global::Android.Widget.Orientation.Vertical,
            Clickable = true,
            Focusable = true,
            ContentDescription = label
        };
        container.SetGravity(GravityFlags.CenterHorizontal);
        container.Click += (_, _) => onClick();

        var diameter = presentation == ButtonPresentation.LargeIconWithLabel ? Dp(72) : Dp(64);
        var iconSp = presentation == ButtonPresentation.LargeIconWithLabel ? 32f : 28f;
        var labelSp = presentation == ButtonPresentation.LargeIconWithLabel
            ? Math.Max(16f, _palette.FontCaption + 2f)
            : Math.Max(14f, _palette.FontCaption);

        var circle = new TextView(this)
        {
            Text = icon,
            Gravity = GravityFlags.Center,
            ImportantForAccessibility = ImportantForAccessibility.No
        };
        circle.SetTypeface(_iconFont ?? Typeface.Default, TypefaceStyle.Normal);
        circle.SetTextSize(ComplexUnitType.Sp, iconSp);
        circle.SetTextColor(_palette.Text);
        circle.Background = RoundRect(_palette.SurfaceVariant, diameter / 2f, _palette.Stroke);
        container.AddView(circle, new LinearLayout.LayoutParams(diameter, diameter) { Gravity = GravityFlags.CenterHorizontal });

        var caption = new TextView(this)
        {
            Text = label,
            Gravity = GravityFlags.CenterHorizontal,
            ImportantForAccessibility = ImportantForAccessibility.No
        };
        caption.SetTextSize(ComplexUnitType.Sp, labelSp);
        caption.SetTextColor(_palette.Text);
        caption.SetTypeface(Typeface.DefaultBold, TypefaceStyle.Bold);
        caption.SetMaxLines(2);
        container.AddView(caption, WithTopMargin(Dp(6)));

        return new ToggleControl(container, circle, circle, caption, presentation);
    }

    private LinearLayout BuildRoundActionButton(string icon, string label, Color fill, Color onFill, int diameterDp, Action onClick)
    {
        var container = new LinearLayout(this)
        {
            Orientation = global::Android.Widget.Orientation.Vertical,
            Clickable = true,
            Focusable = true,
            ContentDescription = label
        };
        container.SetGravity(GravityFlags.CenterHorizontal);
        container.Click += (_, _) => onClick();

        var diameter = Dp(diameterDp);
        var circle = new TextView(this)
        {
            Text = icon,
            Gravity = GravityFlags.Center,
            ImportantForAccessibility = ImportantForAccessibility.No
        };
        circle.SetTypeface(_iconFont ?? Typeface.Default, TypefaceStyle.Normal);
        circle.SetTextSize(ComplexUnitType.Sp, 36f);
        circle.SetTextColor(onFill);
        circle.Background = RoundRect(fill, diameter / 2f, null);
        circle.Elevation = Dp(3);
        container.AddView(circle, new LinearLayout.LayoutParams(diameter, diameter) { Gravity = GravityFlags.CenterHorizontal });

        var caption = new TextView(this)
        {
            Text = label,
            Gravity = GravityFlags.CenterHorizontal,
            ImportantForAccessibility = ImportantForAccessibility.No
        };
        caption.SetTextSize(ComplexUnitType.Sp, Math.Max(15f, _palette.FontCaption));
        caption.SetTextColor(_palette.Text);
        caption.SetTypeface(Typeface.DefaultBold, TypefaceStyle.Bold);
        container.AddView(caption, WithTopMargin(Dp(8)));

        return container;
    }

    private Button BuildPillButton(string text, Color background, Color foreground, bool outlined)
    {
        var button = new Button(this)
        {
            Text = text,
            Gravity = GravityFlags.Center
        };
        button.SetAllCaps(false);
        button.SetTextSize(ComplexUnitType.Sp, _palette.FontButton);
        button.SetTextColor(foreground);
        button.SetTypeface(Typeface.DefaultBold, TypefaceStyle.Bold);
        button.SetMinimumHeight(Dp(56));
        button.SetMinHeight(Dp(56));
        button.SetPadding(Dp(16), Dp(12), Dp(16), Dp(12));
        button.Background = RoundRect(background, Dp(20), outlined ? _palette.Stroke : null);
        return button;
    }

    private void Apply()
    {
        var vm = _viewModel;
        if (vm is null)
        {
            return;
        }

        UpdateAvatar(vm.CallerPhotoUri, vm.CallerInitials, vm.CallerName);
        SetText(_caller, vm.CallerName);
        SetText(_number, vm.NumberText, vm.HasNumberText);
        SetText(_statusLine, vm.StatusWithDurationText);
        SetText(_error, vm.ErrorMessage, vm.HasError);
        SetText(_digits, vm.KeypadDigits, vm.KeypadDigits.Length > 0);

        if (_builtPresentation != vm.ButtonPresentation || _builtToggleColumns != vm.ToggleColumns)
        {
            RebuildToggleGrid(vm.ButtonPresentation, vm.ToggleColumns);
        }

        SetVisible(_ringingButtons, vm.IsRinging);
        SetVisible(_callControls, vm.ShowsCallControls);
        SetVisible(_resume, vm.IsHolding);
        SetVisible(_keypadSheet, vm.IsKeypadVisible);

        ApplyToggleState(_speakerToggle, AppResources.InCallSpeaker, vm.IsSpeakerOn);
        ApplyToggleState(_muteToggle, AppResources.InCallMute, vm.IsMuted);
        ApplyToggleState(_keypadToggle, AppResources.InCallKeypadLabel, vm.IsKeypadVisible);

        // Turn the display off at the ear only while talking through the earpiece; speaker or keypad keeps it awake.
        if (vm.ShowsCallControls && !vm.IsSpeakerOn && !vm.IsKeypadVisible)
        {
            AcquireProximityLock();
        }
        else
        {
            ReleaseProximityLock();
        }
    }

    private void UpdateAvatar(string? photoUri, string? initials, string callerName)
    {
        if (_avatarFrame is null || _avatarImage is null || _avatarFallback is null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(photoUri))
        {
            if (!string.Equals(_loadedPhotoUri, photoUri, StringComparison.Ordinal))
            {
                _loadedPhotoUri = photoUri;
                var bitmap = TryLoadContactPhoto(photoUri);
                if (bitmap is not null)
                {
                    _avatarImage.SetImageBitmap(bitmap);
                    _avatarImage.Visibility = ViewStates.Visible;
                    _avatarFallback.Visibility = ViewStates.Gone;
                    return;
                }
            }
            else if (_avatarImage.Visibility == ViewStates.Visible)
            {
                return;
            }
        }
        else
        {
            _loadedPhotoUri = null;
        }

        _avatarImage.Visibility = ViewStates.Gone;
        _avatarFallback.Visibility = ViewStates.Visible;

        if (!string.IsNullOrEmpty(initials))
        {
            var bg = AvatarPalette[AvatarInitials.PaletteIndex(callerName, AvatarPalette.Length)];
            _avatarFrame.Background = RoundRect(bg, Dp(48), _palette.Stroke);
            _avatarFallback.SetTypeface(Typeface.DefaultBold, TypefaceStyle.Bold);
            _avatarFallback.SetTextSize(ComplexUnitType.Sp, 34f);
            _avatarFallback.SetTextColor(Color.White);
            _avatarFallback.Text = initials;
        }
        else
        {
            _avatarFrame.Background = RoundRect(_palette.SurfaceVariant, Dp(48), _palette.Stroke);
            _avatarFallback.SetTypeface(_iconFont ?? Typeface.Default, TypefaceStyle.Normal);
            _avatarFallback.SetTextSize(ComplexUnitType.Sp, 46f);
            _avatarFallback.SetTextColor(_palette.TextSecondary);
            _avatarFallback.Text = Icons.Person;
        }
    }

    private Bitmap? TryLoadContactPhoto(string photoUri)
    {
        try
        {
            if (photoUri.StartsWith("content://", StringComparison.OrdinalIgnoreCase)
                || photoUri.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
            {
                var uri = Uri.Parse(photoUri);
                if (uri is null)
                {
                    return null;
                }

                using var stream = ContentResolver?.OpenInputStream(uri);
                return stream is null ? null : BitmapFactory.DecodeStream(stream);
            }

            return File.Exists(photoUri) ? BitmapFactory.DecodeFile(photoUri) : null;
        }
        catch (Exception ex)
        {
            Log().LogDebug(ex, "Loading contact photo for call screen failed");
            return null;
        }
    }

    private void ApplyToggleState(ToggleControl? control, string label, bool active)
    {
        if (control is null)
        {
            return;
        }

        var fill = active ? _palette.Primary : _palette.SurfaceVariant;
        var fg = active ? _palette.OnPrimary : _palette.Text;
        var stroke = active ? (Color?)null : _palette.Stroke;

        if (control.Presentation == ButtonPresentation.TextOnly)
        {
            control.Surface.Background = RoundRect(fill, Dp(20), stroke);
            if (control.Surface is Button btn)
            {
                btn.SetTextColor(fg);
            }
        }
        else
        {
            var radius = control.Presentation == ButtonPresentation.LargeIconWithLabel ? Dp(36) : Dp(32);
            control.Surface.Background = RoundRect(fill, radius, stroke);
            control.IconView?.SetTextColor(fg);
        }

        control.Root.ContentDescription = active ? $"{label}, {AppResources.CommonSelectedHint}" : label;
    }

    private void ApplySystemBarColors()
    {
        if (Window is null)
        {
            return;
        }

#pragma warning disable CA1422 // StatusBarColor/NavigationBarColor kept for API < 35 compatibility
        Window.SetStatusBarColor(_palette.Background);
        Window.SetNavigationBarColor(_palette.Background);
#pragma warning restore CA1422

        var luminance = (0.299 * _palette.Background.R + 0.587 * _palette.Background.G + 0.114 * _palette.Background.B) / 255.0;
        var isLight = luminance > 0.5;
        var controller = WindowCompat.GetInsetsController(Window, Window.DecorView);
        if (controller is not null)
        {
            controller.AppearanceLightStatusBars = isLight;
            controller.AppearanceLightNavigationBars = isLight;
        }
    }

    private Typeface? LoadIconFont()
    {
        try
        {
            return Assets is null ? null : Typeface.CreateFromAsset(Assets, "MaterialIconsOutlined-Regular.otf");
        }
        catch (Exception ex)
        {
            Log().LogWarning(ex, "Loading MaterialIcons font for call screen failed");
            return null;
        }
    }

    private TextView CreateLabel(float sp, Color color, TypefaceStyle style)
    {
        var label = new TextView(this) { Gravity = GravityFlags.CenterHorizontal };
        label.SetTextSize(ComplexUnitType.Sp, sp);
        label.SetTextColor(color);
        label.SetTypeface(style == TypefaceStyle.Bold ? Typeface.DefaultBold : Typeface.Default, style);
        return label;
    }

    private static void SetText(TextView? view, string? text, bool visible = true)
    {
        if (view is null)
        {
            return;
        }

        view.Text = text ?? string.Empty;
        view.Visibility = visible && !string.IsNullOrEmpty(text) ? ViewStates.Visible : ViewStates.Gone;
    }

    private static void SetVisible(View? view, bool visible)
    {
        if (view is not null)
        {
            view.Visibility = visible ? ViewStates.Visible : ViewStates.Gone;
        }
    }

    private GradientDrawable RoundRect(Color fill, float radiusPx, Color? stroke)
    {
        var shape = new GradientDrawable();
        shape.SetColor(fill);
        shape.SetCornerRadius(radiusPx);
        if (stroke is { } color)
        {
            shape.SetStroke(Dp(1), color);
        }

        return shape;
    }

    private GradientDrawable TopRoundedRect(Color fill, float radiusPx, Color stroke)
    {
        var shape = new GradientDrawable();
        shape.SetColor(fill);
        shape.SetCornerRadii([radiusPx, radiusPx, radiusPx, radiusPx, 0f, 0f, 0f, 0f]);
        shape.SetStroke(Dp(1), stroke);
        return shape;
    }

    private static LinearLayout.LayoutParams FullWidth() =>
        new(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);

    private static LinearLayout.LayoutParams WithTopMargin(int topMargin) =>
        new(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { TopMargin = topMargin };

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

    private sealed record ToggleControl(View Root, View Surface, TextView? IconView, TextView LabelView, ButtonPresentation Presentation);

    private sealed class CircleOutlineProvider : ViewOutlineProvider
    {
        public override void GetOutline(View? view, Outline? outline)
        {
            if (view is not null && outline is not null)
            {
                outline.SetOval(0, 0, view.Width, view.Height);
            }
        }
    }

    private sealed class SwipeDownToCloseListener : Java.Lang.Object, View.IOnTouchListener
    {
        private readonly float _thresholdPx;
        private readonly Action _onClose;
        private float _startY;

        public SwipeDownToCloseListener(float thresholdPx, Action onClose)
        {
            _thresholdPx = thresholdPx;
            _onClose = onClose;
        }

        public bool OnTouch(View? v, MotionEvent? e)
        {
            if (e is null)
            {
                return false;
            }

            switch (e.ActionMasked)
            {
                case MotionEventActions.Down:
                    _startY = e.RawY;
                    return false;
                case MotionEventActions.Up:
                    if (e.RawY - _startY >= _thresholdPx)
                    {
                        _onClose();
                        return true;
                    }

                    return false;
                default:
                    return false;
            }
        }
    }

    /// <summary>
    /// Back closes only the keypad sheet when open (never ends the call); while ringing it does nothing;
    /// otherwise it leaves the call screen while the call continues (and the green banner leads right back).
    /// </summary>
    private sealed class CallScreenBackHandler : OnBackPressedCallback
    {
        private readonly InCallActivity _activity;

        public CallScreenBackHandler(InCallActivity activity)
            : base(true)
        {
            _activity = activity;
        }

        public override void HandleOnBackPressed()
        {
            if (_activity._viewModel?.IsKeypadVisible == true)
            {
                _activity._viewModel.CloseKeypadCommand.Execute(null);
                return;
            }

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
        Color SurfaceVariant,
        Color Stroke,
        Color Text,
        Color TextSecondary,
        Color Primary,
        Color OnPrimary,
        Color Danger,
        Color OnDanger,
        Color AnswerGreen,
        Color OnAnswerGreen,
        float FontCaption,
        float FontBody,
        float FontSubheadline,
        float FontHeadline,
        float FontButton)
    {
        public static Palette Fallback { get; } = new(
            Color.ParseColor("#F8F9FA"),
            Color.White,
            Color.ParseColor("#E9EEF5"),
            Color.ParseColor("#C4CCD4"),
            Color.ParseColor("#1B1F23"),
            Color.ParseColor("#57606A"),
            Color.ParseColor("#1565C0"),
            Color.White,
            Color.ParseColor("#C62828"),
            Color.White,
            Color.ParseColor("#1B7F3B"),
            Color.White,
            15,
            18,
            22,
            28,
            20);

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
                ColorOf(ThemeColorKeys.FocusBackground, Fallback.SurfaceVariant),
                ColorOf(ThemeColorKeys.SurfaceStroke, Fallback.Stroke),
                ColorOf(ThemeColorKeys.TextPrimary, Fallback.Text),
                ColorOf(ThemeColorKeys.TextSecondary, Fallback.TextSecondary),
                ColorOf(ThemeColorKeys.Primary, Fallback.Primary),
                ColorOf(ThemeColorKeys.OnPrimary, Fallback.OnPrimary),
                ColorOf(ThemeColorKeys.Emergency, Fallback.Danger),
                ColorOf(ThemeColorKeys.OnEmergency, Fallback.OnDanger),
                ColorOf(ThemeColorKeys.OngoingCallBanner, Fallback.AnswerGreen),
                ColorOf(ThemeColorKeys.OnOngoingCallBanner, Fallback.OnAnswerGreen),
                SizeOf("FontSizeCaption", Fallback.FontCaption),
                SizeOf("FontSizeBody", Fallback.FontBody),
                SizeOf("FontSizeSubheadline", Fallback.FontSubheadline),
                SizeOf("FontSizeHeadline", Fallback.FontHeadline),
                SizeOf("FontSizeButton", Fallback.FontButton));
        }
    }
}
