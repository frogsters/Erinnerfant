using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model for the appearance settings (theme, contrast, text size).
/// Changes are saved immediately and applied live by the theme service.
/// </summary>
public class SettingsViewModel : ViewModelBase
{
    private readonly ISettingsService _settings;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsViewModel"/> class.
    /// </summary>
    public SettingsViewModel(ISettingsService settings, ILogger<SettingsViewModel> logger)
        : base(logger)
    {
        _settings = settings;
        var current = settings.Current;

        Groups = new[]
        {
            new SettingGroupViewModel(
                AppResources.SettingsThemeTitle,
                current.Theme,
                new (string, object)[]
                {
                    (AppResources.ThemeSystem, ThemeMode.System),
                    (AppResources.ThemeLight, ThemeMode.Light),
                    (AppResources.ThemeDark, ThemeMode.Dark)
                },
                value => Save(s => s with { Theme = (ThemeMode)value })),
            new SettingGroupViewModel(
                AppResources.SettingsContrastTitle,
                current.Contrast,
                new (string, object)[]
                {
                    (AppResources.ContrastNormal, ContrastMode.Normal),
                    (AppResources.ContrastHigh, ContrastMode.High)
                },
                value => Save(s => s with { Contrast = (ContrastMode)value })),
            new SettingGroupViewModel(
                AppResources.SettingsTextScaleTitle,
                current.TextScale,
                new (string, object)[]
                {
                    (AppResources.TextScaleNormal, TextScale.Normal),
                    (AppResources.TextScaleLarge, TextScale.Large),
                    (AppResources.TextScaleExtraLarge, TextScale.ExtraLarge)
                },
                value => Save(s => s with { TextScale = (TextScale)value }))
        };
    }

    /// <summary>Gets the settings groups shown on the page.</summary>
    public IReadOnlyList<SettingGroupViewModel> Groups { get; }

    private void Save(Func<AppSettings, AppSettings> change)
    {
        try
        {
            _settings.Save(change(_settings.Current));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Saving settings failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }
}
