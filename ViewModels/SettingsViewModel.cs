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
            new ChoiceGroupViewModel(
                AppResources.SettingsThemeTitle,
                current.Theme,
                new Choice[]
                {
                    new(AppResources.ThemeSystem, ThemeMode.System),
                    new(AppResources.ThemeLight, ThemeMode.Light),
                    new(AppResources.ThemeDark, ThemeMode.Dark)
                },
                value => Save(s => s with { Theme = (ThemeMode)value })),
            new ChoiceGroupViewModel(
                AppResources.SettingsContrastTitle,
                current.Contrast,
                new Choice[]
                {
                    new(AppResources.ContrastSystem, ContrastMode.System),
                    new(AppResources.ContrastNormal, ContrastMode.Normal),
                    new(AppResources.ContrastHigh, ContrastMode.High)
                },
                value => Save(s => s with { Contrast = (ContrastMode)value })),
            new ChoiceGroupViewModel(
                AppResources.SettingsTextScaleTitle,
                current.TextScale,
                new Choice[]
                {
                    new(AppResources.TextScaleSmall, TextScale.Small),
                    new(AppResources.TextScaleNormal, TextScale.Normal),
                    new(AppResources.TextScaleLarge, TextScale.Large),
                    new(AppResources.TextScaleExtraLarge, TextScale.ExtraLarge)
                },
                value => Save(s => s with { TextScale = (TextScale)value }))
        };
    }

    /// <summary>Gets the settings groups shown on the page.</summary>
    public IReadOnlyList<ChoiceGroupViewModel> Groups { get; }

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
