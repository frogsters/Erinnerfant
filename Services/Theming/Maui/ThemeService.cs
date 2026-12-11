using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Core.Platform;
using Erinnerfant.Models;
using Erinnerfant.Resources.Themes;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Theming.Maui;

/// <summary>
/// Applies theme, contrast and text size by swapping resource dictionaries at runtime.
/// Styles reference the swapped keys through <c>DynamicResource</c>, so no restart is needed.
/// </summary>
public sealed class ThemeService : IThemeService
{
    private const string PageBackgroundKey = "PageBackground";

    private readonly ISettingsService _settings;
    private readonly ILogger<ThemeService> _logger;
    private ResourceDictionary? _palette;
    private ResourceDictionary? _sizes;
    private bool _initialized;

    /// <summary>
    /// Initializes a new instance of the <see cref="ThemeService"/> class.
    /// </summary>
    public ThemeService(ISettingsService settings, ILogger<ThemeService> logger)
    {
        _settings = settings;
        _logger = logger;
    }

    /// <inheritdoc />
    public void Initialize()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        var app = Application.Current ?? throw new InvalidOperationException("No application instance.");

        _settings.Changed += (_, _) => Apply();
        app.RequestedThemeChanged += (_, _) =>
        {
            if (_settings.Current.Theme == ThemeMode.System)
            {
                Apply();
            }
        };

        Apply();
    }

    private static ResourceDictionary CreatePalette(PaletteKind kind) => kind switch
    {
        PaletteKind.LightNormal => new LightNormalPalette(),
        PaletteKind.LightHigh => new LightHighPalette(),
        PaletteKind.DarkNormal => new DarkNormalPalette(),
        _ => new DarkHighPalette()
    };

    private static ResourceDictionary CreateScaledSizes(double factor)
    {
        var scaled = new ResourceDictionary();
        foreach (var (key, value) in new Sizes())
        {
            if (value is double size)
            {
                scaled[key] = Math.Round(size * factor);
            }
        }

        return scaled;
    }

    private static void Replace(ICollection<ResourceDictionary> dictionaries, ref ResourceDictionary? current, ResourceDictionary next)
    {
        if (current is not null)
        {
            dictionaries.Remove(current);
        }

        dictionaries.Add(next);
        current = next;
    }

    private void Apply()
    {
        var app = Application.Current;
        if (app is null)
        {
            return;
        }

        var settings = _settings.Current;
        app.UserAppTheme = settings.Theme switch
        {
            ThemeMode.Light => AppTheme.Light,
            ThemeMode.Dark => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };

        var kind = ThemeResolver.ResolvePalette(settings, app.RequestedTheme == AppTheme.Dark);
        var dictionaries = app.Resources.MergedDictionaries;
        var palette = CreatePalette(kind);

        Replace(dictionaries, ref _palette, palette);
        Replace(dictionaries, ref _sizes, CreateScaledSizes(ThemeResolver.GetFontScale(settings.TextScale)));

        ApplySystemBars(palette, kind is PaletteKind.DarkNormal or PaletteKind.DarkHigh);
        _logger.LogInformation("Applied palette {Palette} with text scale {Scale}", kind, settings.TextScale);
    }

    private void ApplySystemBars(ResourceDictionary palette, bool dark)
    {
        try
        {
            if (palette[PageBackgroundKey] is Color background)
            {
                StatusBar.SetColor(background);
            }

            StatusBar.SetStyle(dark ? StatusBarStyle.LightContent : StatusBarStyle.DarkContent);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not update the status bar");
        }
    }
}
