using Erinnerfant.Models;
using Erinnerfant.Resources.Themes;
using Erinnerfant.Services.Accessibility;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Theming.Maui;

/// <summary>
/// Applies theme, contrast, Material You colors, text size, the matching spacing and the start page colors by swapping
/// resource dictionaries at runtime.
/// Styles reference the swapped keys through <c>DynamicResource</c>, so no restart is needed.
/// </summary>
/// <remarks>
/// Applying is idempotent: the dictionaries are only replaced when an input (settings, device theme,
/// wallpaper colors or system accessibility) actually changed.
/// </remarks>
public sealed class ThemeService : IThemeService
{
    private readonly ISettingsService _settings;
    private readonly IDynamicColorProvider _dynamicColors;
    private readonly ISystemAccessibilityService _accessibility;
    private readonly ISystemBarService _systemBars;
    private readonly ILogger<ThemeService> _logger;
    private ResourceDictionary? _palette;
    private ResourceDictionary? _sizes;
    private ResourceDictionary? _diary;
    private ResourceDictionary? _dashboard;
    private ThemeInputs? _applied;
    private bool _initialized;

    /// <summary>
    /// Initializes a new instance of the <see cref="ThemeService"/> class.
    /// </summary>
    public ThemeService(
        ISettingsService settings,
        IDynamicColorProvider dynamicColors,
        ISystemAccessibilityService accessibility,
        ISystemBarService systemBars,
        ILogger<ThemeService> logger)
    {
        _settings = settings;
        _dynamicColors = dynamicColors;
        _accessibility = accessibility;
        _systemBars = systemBars;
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
        _accessibility.Changed += (_, _) => Apply();
        app.RequestedThemeChanged += (_, _) => Apply();

        Apply();
    }

    /// <inheritdoc />
    public void Refresh()
    {
        if (!_initialized)
        {
            return;
        }

        // Raises Changed (and thus Apply) when the accessibility state differs; Apply also picks up new wallpaper colors.
        _accessibility.Refresh();
        Apply();
    }

    private static ResourceDictionary CreatePalette(PaletteKind kind) => kind switch
    {
        PaletteKind.LightNormal => new LightNormalPalette(),
        PaletteKind.LightHigh => new LightHighPalette(),
        PaletteKind.DarkNormal => new DarkNormalPalette(),
        _ => new DarkHighPalette()
    };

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

        try
        {
            var settings = _settings.Current;
            app.UserAppTheme = settings.Theme switch
            {
                ThemeMode.Light => AppTheme.Light,
                ThemeMode.Dark => AppTheme.Dark,
                _ => AppTheme.Unspecified
            };

            var inputs = ReadInputs(settings, app.RequestedTheme == AppTheme.Dark);
            if (inputs == _applied)
            {
                return;
            }

            var palette = CreatePalette(inputs.Palette);
            var colors = ApplyDynamicColors(palette, inputs);
            var fontScale = ThemeResolver.GetEffectiveFontScale(settings.TextScale, inputs.Accessibility.FontScale);
            var spacingScale = SizeScaler.GetSpacingScale(settings.TextScale);
            var cardFontScale = CardTypography.GetFontScale(settings.TextScale, inputs.Accessibility.FontScale);

            var dictionaries = app.Resources.MergedDictionaries;
            Replace(dictionaries, ref _palette, palette);
            var sizes = ScaledResources.CreateAppWide(fontScale, spacingScale, cardFontScale);
            AddDashboardLayout(sizes, settings.TextScale);
            Replace(dictionaries, ref _sizes, sizes);
            var dashboard = DashboardResources.Create(DashboardColors.For(inputs.Palette));
            var highContrast = ThemeResolver.UsesHighContrast(settings.Contrast, inputs.Accessibility.IsHighContrastEnabled);
            dashboard[DashboardColorKeys.TaskBarProgress] = PaletteResources.ToColor(TaskBarProgressColor.Derive(colors.Primary, colors.OnPrimary, highContrast));
            var pageBackground = DashboardColors.For(inputs.Palette).FlatBackground;
            dashboard[DashboardColorKeys.SectionDivider] = PaletteResources.ToColor(SectionDividerColor.Derive(pageBackground, colors.TextPrimary, highContrast));
            foreach (var (kind, color) in MetricColors.For(inputs.Palette))
            {
                dashboard[MetricColors.Key(kind)] = PaletteResources.ToColor(color);
            }

            Replace(dictionaries, ref _dashboard, dashboard);
            Replace(dictionaries, ref _diary, DashboardResources.Create(DiaryColors.For(inputs.Palette)));
            _applied = inputs;

            _systemBars.Apply(new SystemBarAppearance(colors.PageBackground, ThemeResolver.IsDark(inputs.Palette), colors.TextPrimary, colors.Danger));
            _logger.LogInformation(
                "Applied palette {Palette} (dynamic colors: {Dynamic}) with text scale {Scale} ({Factor:F2} at system font scale {SystemScale:F2}, spacing {SpacingFactor:F2}, cards {CardFactor:F2})",
                inputs.Palette,
                inputs.Seed is not null,
                settings.TextScale,
                fontScale,
                inputs.Accessibility.FontScale,
                spacingScale,
                cardFontScale);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Applying the theme failed");
        }
    }

    /// <summary>Adds the stepped start page sizes of the text size tier and the task bar progress color.</summary>
    private static void AddDashboardLayout(ResourceDictionary sizes, TextScale textScale)
    {
        foreach (var (key, value) in DashboardLayoutMetrics.GetResources(textScale))
        {
            sizes[key] = value;
        }

        var visitorsRight = (double)sizes[DashboardLayoutMetrics.VisitorsRightMarginKey];
        sizes[DashboardLayoutMetrics.VisitorsRightMarginKey] = new Thickness(0, 0, visitorsRight, -10);
    }

    private ThemeInputs ReadInputs(AppSettings settings, bool systemIsDark)
    {
        var accessibility = _accessibility.Current;
        var kind = ThemeResolver.ResolvePalette(settings, systemIsDark, accessibility.IsHighContrastEnabled);
        var seed = ThemeResolver.ShouldUseDynamicColors(settings, kind, _dynamicColors.IsSupported)
            && _dynamicColors.TryGetSeed(out var dynamicSeed)
                ? dynamicSeed
                : null;
        return new ThemeInputs(settings, kind, accessibility, seed);
    }

    private ThemePalette ApplyDynamicColors(ResourceDictionary palette, ThemeInputs inputs)
    {
        var basePalette = PaletteResources.Read(palette);
        if (inputs.Seed is null)
        {
            return basePalette;
        }

        if (!DynamicPaletteBuilder.TryBuild(basePalette, inputs.Seed, ThemeResolver.IsDark(inputs.Palette), out var dynamic))
        {
            _logger.LogWarning("Material You colors do not reach the required contrast; keeping the Erinnerfant palette");
            return basePalette;
        }

        PaletteResources.Write(palette, dynamic);
        return dynamic;
    }

    /// <summary>Everything the applied theme depends on; equal inputs need no re-apply.</summary>
    private sealed record ThemeInputs(
        AppSettings Settings,
        PaletteKind Palette,
        SystemAccessibilityState Accessibility,
        DynamicColorSeed? Seed);
}
