using Android.App;
using Android.Graphics;
using Android.Util;
using Android.Views;
using Android.Widget;
using AndroidX.Core.View;
using Erinnerfant.Resources;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Theming;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;
using AndroidColor = Android.Graphics.Color;
using AView = Android.Views.View;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// Native status bar of the kiosk mode (issue #50), drawn into the status bar band at the very top of the window,
/// above the shell navigation bar and on every page. Android hides its own status icons while the app is pinned.
/// </summary>
/// <remarks>
/// The bar is the last child of the decor view, as high as the status bar and cutout inset, and only shown while
/// <see cref="IKioskStatusService.IsVisible"/>. It is not clickable, so every touch reaches the app below. The time
/// sits on the left and the icons on the right, keeping a centered camera punch hole free; corner cutouts push the
/// content inwards. Colors follow the live <see cref="ISystemBarService.Appearance"/> of the active theme.
/// </remarks>
public sealed class AndroidKioskStatusBar
{
    private const int HorizontalPaddingDp = 16;
    private const int CutoutGapDp = 8;
    private const int ItemGapDp = 6;

    private readonly IKioskStatusService _status;
    private readonly ISystemBarService _systemBars;
    private readonly IFontManager _fonts;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<AndroidKioskStatusBar> _logger;
    private Activity? _activity;
    private FrameLayout? _bar;
    private TextView? _time;
    private TextView? _mute;
    private TextView? _network;
    private TextView? _batteryIcon;
    private TextView? _batteryText;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidKioskStatusBar"/> class.
    /// </summary>
    public AndroidKioskStatusBar(
        IKioskStatusService status,
        ISystemBarService systemBars,
        IFontManager fonts,
        IUiDispatcher dispatcher,
        ILogger<AndroidKioskStatusBar> logger)
    {
        _status = status;
        _systemBars = systemBars;
        _fonts = fonts;
        _dispatcher = dispatcher;
        _logger = logger;
    }

    /// <summary>Adds the hidden bar to the window of <paramref name="activity"/>.</summary>
    public void Attach(Activity activity)
    {
        ArgumentNullException.ThrowIfNull(activity);
        Detach(_activity);

        try
        {
            if (activity.Window?.DecorView is not ViewGroup decor)
            {
                return;
            }

            _activity = activity;
            _bar = CreateBar(activity);
            decor.AddView(_bar, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, GravityFlags.Top));
            ViewCompat.SetOnApplyWindowInsetsListener(_bar, new InsetsListener(this));

            _status.Changed += OnStateChanged;
            _systemBars.AppearanceChanged += OnStateChanged;
            Render(null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Adding the kiosk status bar failed");
        }
    }

    /// <summary>Removes the bar again when <paramref name="activity"/> is destroyed.</summary>
    public void Detach(Activity? activity)
    {
        if (activity is null || !ReferenceEquals(activity, _activity))
        {
            return;
        }

        _status.Changed -= OnStateChanged;
        _systemBars.AppearanceChanged -= OnStateChanged;
        try
        {
            (_bar?.Parent as ViewGroup)?.RemoveView(_bar);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Removing the kiosk status bar failed");
        }

        _activity = null;
        _bar = null;
        _time = _mute = _network = _batteryIcon = _batteryText = null;
    }

    private void OnStateChanged(object? sender, EventArgs e) => _dispatcher.Post(() => Render(null));

    private FrameLayout CreateBar(Activity activity)
    {
        var bar = new FrameLayout(activity)
        {
            Clickable = false,
            LongClickable = false,
            Focusable = false,
            Visibility = ViewStates.Gone,
            ImportantForAccessibility = ImportantForAccessibility.Yes
        };

        var row = new LinearLayout(activity) { Orientation = Orientation.Horizontal };
        row.SetGravity(GravityFlags.CenterVertical);

        _time = CreateText(activity, Typeface.DefaultBold);
        var icons = _fonts.GetTypeface(Microsoft.Maui.Font.OfSize(Icons.FontAlias, 0)) ?? Typeface.Default;
        _mute = CreateText(activity, icons);
        _network = CreateText(activity, icons);
        _batteryIcon = CreateText(activity, icons);
        _batteryText = CreateText(activity, Typeface.DefaultBold);

        row.AddView(_time, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent));
        row.AddView(new AView(activity), new LinearLayout.LayoutParams(0, 1, 1f));
        foreach (var view in new[] { _mute, _network, _batteryIcon, _batteryText })
        {
            var parameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
            parameters.LeftMargin = Dp(activity, ItemGapDp);
            row.AddView(view, parameters);
        }

        bar.AddView(row, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
        return bar;
    }

    private static TextView CreateText(Activity activity, Typeface? typeface)
    {
        var text = new TextView(activity)
        {
            ImportantForAccessibility = ImportantForAccessibility.No,
            Clickable = false,
            Focusable = false
        };
        text.SetTypeface(typeface, TypefaceStyle.Normal);
        text.SetIncludeFontPadding(false);
        text.SetMaxLines(1);
        text.Gravity = GravityFlags.CenterVertical;
        return text;
    }

    private void Render(WindowInsetsCompat? insets)
    {
        if (_bar is not { } bar || _activity is not { } activity)
        {
            return;
        }

        try
        {
            insets ??= ViewCompat.GetRootWindowInsets(bar);
            var band = insets?.GetInsets(WindowInsetsCompat.Type.StatusBars() | WindowInsetsCompat.Type.DisplayCutout());
            var height = band?.Top ?? 0;
            var presentation = _status.Current;

            if (presentation is null || height <= 0)
            {
                bar.Visibility = ViewStates.Gone;
                return;
            }

            ApplyLayout(activity, bar, insets, band!, height);
            ApplyColors();
            ApplyContent(presentation, height, activity);

            bar.ContentDescription = presentation.Description;
            bar.Visibility = ViewStates.Visible;
            bar.BringToFront();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Updating the kiosk status bar failed");
        }
    }

    private static void ApplyLayout(Activity activity, FrameLayout bar, WindowInsetsCompat? insets, AndroidX.Core.Graphics.Insets band, int height)
    {
        var width = (bar.Parent as AView)?.Width ?? bar.Width;
        var left = band.Left + Dp(activity, HorizontalPaddingDp);
        var right = band.Right + Dp(activity, HorizontalPaddingDp);

        // A centered punch hole stays between time and icons; a corner cutout pushes that side inwards.
        if (width > 0 && insets?.DisplayCutout?.BoundingRects is { } cutouts)
        {
            foreach (var cutout in cutouts)
            {
                if (cutout.Top >= height)
                {
                    continue;
                }

                if (cutout.CenterX() < width / 3)
                {
                    left = Math.Max(left, cutout.Right + Dp(activity, CutoutGapDp));
                }
                else if (cutout.CenterX() > width * 2 / 3)
                {
                    right = Math.Max(right, width - cutout.Left + Dp(activity, CutoutGapDp));
                }
            }
        }

        bar.SetPadding(left, 0, right, 0);
        if (bar.LayoutParameters is { } parameters && parameters.Height != height)
        {
            parameters.Height = height;
            bar.LayoutParameters = parameters;
        }
    }

    private void ApplyColors()
    {
        var appearance = _systemBars.Appearance;
        var background = appearance is null ? AndroidColor.White : ToColor(appearance.Background);
        var foreground = appearance is null ? AndroidColor.Black : ToColor(appearance.Foreground);
        var warning = appearance is null ? AndroidColor.Red : ToColor(appearance.Warning);

        _bar!.SetBackgroundColor(background);
        foreach (var view in new[] { _time, _mute, _network })
        {
            view!.SetTextColor(foreground);
        }

        var battery = _status.Current?.IsBatteryWarning == true ? warning : foreground;
        _batteryIcon!.SetTextColor(battery);
        _batteryText!.SetTextColor(battery);
    }

    private void ApplyContent(KioskStatusPresentation presentation, int height, Activity activity)
    {
        // Sized from the band, not the font scale, so even the largest text setting fits the status bar.
        var textSize = Math.Min(height * 0.5f, Dp(activity, 16));
        var iconSize = Math.Min(height * 0.62f, Dp(activity, 20));

        Show(_time!, presentation.TimeText, textSize);
        Show(_mute!, presentation.MuteGlyph, iconSize);
        Show(_network!, presentation.NetworkGlyph, iconSize);
        Show(_batteryIcon!, presentation.BatteryGlyph, iconSize);
        Show(_batteryText!, presentation.BatteryText, textSize);
    }

    private static void Show(TextView view, string? text, float size)
    {
        view.Visibility = text is null ? ViewStates.Gone : ViewStates.Visible;
        view.Text = text;
        view.SetTextSize(ComplexUnitType.Px, size);
    }

    private static AndroidColor ToColor(RgbColor color) => new(color.R, color.G, color.B);

    private static int Dp(Activity activity, int value) =>
        (int)Math.Round(value * (activity.Resources?.DisplayMetrics?.Density ?? 1f));

    /// <summary>Follows the status bar and cutout insets without consuming them.</summary>
    private sealed class InsetsListener : Java.Lang.Object, IOnApplyWindowInsetsListener
    {
        private readonly AndroidKioskStatusBar _owner;

        public InsetsListener(AndroidKioskStatusBar owner)
        {
            _owner = owner;
        }

        public WindowInsetsCompat? OnApplyWindowInsets(AView? v, WindowInsetsCompat? insets)
        {
            _owner.Render(insets);
            return insets;
        }
    }
}
