using Erinnerfant.Models;
using Erinnerfant.Services.Accessibility;
using Erinnerfant.Services.Demo;
using Erinnerfant.Services.Gamification;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Theming.Maui;

/// <summary>
/// Keeps the scene ground resources (issue #87) in step with the landscape behind the elephant and the active palette.
/// The keys live in the app resources, so every <c>DynamicResource</c> binding follows a change of landscape or theme.
/// </summary>
public sealed class SceneGroundResourceService
{
    private readonly IElephantSceneState _scene;
    private readonly ISettingsService _settings;
    private readonly ISystemAccessibilityService _accessibility;
    private readonly ITamagotchiService _tamagotchi;
    private readonly IDemoMoodOverride? _moodOverride;
    private readonly ILogger<SceneGroundResourceService> _logger;
    private bool _initialized;

    /// <summary>
    /// Initializes a new instance of the <see cref="SceneGroundResourceService"/> class.
    /// </summary>
    public SceneGroundResourceService(
        IElephantSceneState scene,
        ISettingsService settings,
        ISystemAccessibilityService accessibility,
        ITamagotchiService tamagotchi,
        ILogger<SceneGroundResourceService> logger,
        IDemoMoodOverride? moodOverride = null)
    {
        _tamagotchi = tamagotchi;
        _moodOverride = moodOverride;
        _scene = scene;
        _settings = settings;
        _accessibility = accessibility;
        _logger = logger;
    }

    /// <summary>Applies the colors once and follows later changes of landscape, settings, system theme and accessibility.</summary>
    public void Initialize()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        _scene.Changed += (_, _) => ApplyOnMainThread();
        _settings.Changed += (_, _) => ApplyOnMainThread();
        _accessibility.Changed += (_, _) => ApplyOnMainThread();
        if (Application.Current is { } app)
        {
            app.RequestedThemeChanged += (_, _) => ApplyOnMainThread();
        }

        if (_moodOverride is not null)
        {
            _moodOverride.Changed += (_, _) => _ = RefreshSceneAsync();
        }

        Apply();
        _ = RefreshSceneAsync();
    }

    /// <summary>Reads the landscape of the elephant again, e.g. when a page that shows the colors appears.</summary>
    public async Task RefreshSceneAsync()
    {
        try
        {
            var status = await _tamagotchi.GetStatusAsync();
            if (_moodOverride is not null)
            {
                status = _moodOverride.Apply(status);
            }

            _scene.SetScene(TamagotchiLandscape.For(status.Mood));
        }
        catch (Exception ex)
        {
            // The landscape is a friendly extra: the last known scene stays.
            _logger.LogError(ex, "Reading the elephant landscape failed");
        }
    }

    private void ApplyOnMainThread()
    {
        if (MainThread.IsMainThread)
        {
            Apply();
        }
        else
        {
            MainThread.BeginInvokeOnMainThread(Apply);
        }
    }

    private void Apply()
    {
        try
        {
            if (Application.Current is not { } app)
            {
                return;
            }

            var settings = _settings.Current;
            var accessibility = _accessibility.Current;
            var palette = ThemeResolver.ResolvePalette(settings, app.RequestedTheme == AppTheme.Dark, accessibility.IsHighContrastEnabled);
            var highContrast = ThemeResolver.UsesHighContrast(settings.Contrast, accessibility.IsHighContrastEnabled);
            var colors = ReadPalette(app, palette);
            var ground = SceneGroundColors.For(_scene.Scene, palette, colors, highContrast);

            Set(app.Resources, SceneGroundColorKeys.Ground, ground.Ground);
            Set(app.Resources, SceneGroundColorKeys.OnGround, ground.OnGround);
            Set(app.Resources, SceneGroundColorKeys.OnGroundSecondary, ground.OnGroundSecondary);
            Set(app.Resources, SceneGroundColorKeys.Progress, ground.Progress);
            Set(app.Resources, SceneGroundColorKeys.Divider, ground.Divider);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Applying the scene ground colors failed");
        }
    }

    /// <summary>Reads the applied palette colors, so Material You text and accent changes are respected.</summary>
    private static ThemePalette ReadPalette(Application app, PaletteKind palette)
    {
        try
        {
            return PaletteResources.Read(FindPaletteDictionary(app) ?? app.Resources);
        }
        catch (KeyNotFoundException)
        {
            var dictionary = ThemeFallback(palette);
            return PaletteResources.Read(dictionary);
        }
    }

    private static ResourceDictionary? FindPaletteDictionary(Application app) =>
        app.Resources.MergedDictionaries.FirstOrDefault(d => d.ContainsKey(ThemeColorKeys.TextPrimary) && !d.ContainsKey("CardBorder"));

    private static ResourceDictionary ThemeFallback(PaletteKind palette) => palette switch
    {
        PaletteKind.DarkNormal => new Resources.Themes.DarkNormalPalette(),
        PaletteKind.LightHigh => new Resources.Themes.LightHighPalette(),
        PaletteKind.DarkHigh => new Resources.Themes.DarkHighPalette(),
        _ => new Resources.Themes.LightNormalPalette()
    };

    /// <summary>
    /// Sets the key in the app resources and in the merged dictionary that defines its fallback (<c>Styles.xaml</c>),
    /// so a binding finds the current value whichever dictionary it resolves from.
    /// </summary>
    private static void Set(ResourceDictionary resources, string key, RgbColor color)
    {
        var value = PaletteResources.ToColor(color);
        resources[key] = value;
        foreach (var merged in resources.MergedDictionaries.Where(d => d.ContainsKey(key)))
        {
            merged[key] = value;
        }
    }
}
