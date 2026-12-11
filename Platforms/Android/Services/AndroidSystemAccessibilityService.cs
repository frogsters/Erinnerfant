using Android.App;
using Android.Content;
using Android.Views.Accessibility;
using Erinnerfant.Services.Accessibility;
using Microsoft.Extensions.Logging;
using GlobalSettings = Android.Provider.Settings.Global;
using SecureSettings = Android.Provider.Settings.Secure;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// Reads the Android accessibility preferences that matter for Erinnerfant: the system font scale,
/// "high contrast text", on Android 14+ the system contrast level, and whether animations are removed. Call <see cref="Refresh"/> on resume
/// and on configuration changes; the activity does so.
/// </summary>
public sealed class AndroidSystemAccessibilityService : ISystemAccessibilityService
{
    // Settings.Secure.ACCESSIBILITY_HIGH_TEXT_CONTRAST_ENABLED is readable but not part of the public SDK before API 36.
    private const string HighTextContrastSetting = "high_text_contrast_enabled";

    // UiModeManager.Contrast: 0 = standard, 0.5 = medium, 1 = high. Only "high" switches to the high contrast palette.
    private const float HighContrastLevel = 0.75f;

    private readonly ILogger<AndroidSystemAccessibilityService> _logger;
    private SystemAccessibilityState? _current;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidSystemAccessibilityService"/> class.
    /// </summary>
    public AndroidSystemAccessibilityService(ILogger<AndroidSystemAccessibilityService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler<SystemAccessibilityState>? Changed;

    /// <inheritdoc />
    public SystemAccessibilityState Current => _current ??= Read();

    /// <inheritdoc />
    public void Refresh()
    {
        var previous = _current;
        var next = Read();
        _current = next;

        if (previous is not null && previous != next)
        {
            _logger.LogInformation("System accessibility changed to {State}", next);
            Changed?.Invoke(this, next);
        }
    }

    private SystemAccessibilityState Read()
    {
        var context = Platform.CurrentActivity ?? Platform.AppContext;
        var fontScale = context.Resources?.Configuration?.FontScale ?? 1f;
        return new SystemAccessibilityState(fontScale, IsHighContrastEnabled(context), AreAnimationsReduced(context));
    }

    /// <summary>"Remove animations" and the developer option sets the animator duration scale to zero.</summary>
    private bool AreAnimationsReduced(Context context)
    {
        try
        {
            return GlobalSettings.GetFloat(context.ContentResolver, GlobalSettings.AnimatorDurationScale, 1f) == 0f;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading the animation scale failed; assuming animations are on");
            return false;
        }
    }

    private bool IsHighContrastEnabled(Context context)
    {
        try
        {
            return IsHighTextContrastEnabled(context) || IsHighContrastLevel(context);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading the system contrast settings failed; assuming normal contrast");
            return false;
        }
    }

    private static bool IsHighTextContrastEnabled(Context context)
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(36))
        {
            return context.GetSystemService(Context.AccessibilityService) is AccessibilityManager { IsHighContrastTextEnabled: true };
        }

        return SecureSettings.GetInt(context.ContentResolver, HighTextContrastSetting, 0) == 1;
    }

    private static bool IsHighContrastLevel(Context context) =>
        OperatingSystem.IsAndroidVersionAtLeast(34)
        && context.GetSystemService(Context.UiModeService) is UiModeManager uiMode
        && uiMode.Contrast >= HighContrastLevel;
}
