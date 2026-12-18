using System.Globalization;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Accessibility;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Theming;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model for the appearance settings (theme, contrast, simple view, interaction level, colors, text size, the alert tone of the proactive
/// cards, the help button style (with phone previews), the automatic reading of game briefings and the elephant of the start page).
/// Changes are saved immediately and applied live by the theme service.
/// </summary>
public class AppearanceSettingsViewModel : ViewModelBase
{
    private readonly ISettingsService _settings;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppearanceSettingsViewModel"/> class.
    /// </summary>
    public AppearanceSettingsViewModel(
        ISettingsService settings,
        IDynamicColorProvider dynamicColors,
        ISystemAccessibilityService accessibility,
        ILogger<AppearanceSettingsViewModel> logger)
        : base(logger)
    {
        _settings = settings;
        var current = settings.Current;
        var system = accessibility.Current;

        SystemFontHint = system.IsFontEnlarged
            ? string.Format(CultureInfo.CurrentCulture, AppResources.SettingsSystemFontHintFormat, system.FontScale)
            : null;

        var groups = new List<ChoiceGroupViewModel>
        {
            new(
                AppResources.SettingsThemeTitle,
                current.Theme,
                new Choice[]
                {
                    new(AppResources.ThemeSystem, ThemeMode.System, ShortTitle: AppResources.ThemeSystemShort, Preview: ChoicePreview.ForTheme(ThemeMode.System)),
                    new(AppResources.ThemeLight, ThemeMode.Light, Preview: ChoicePreview.ForTheme(ThemeMode.Light)),
                    new(AppResources.ThemeDark, ThemeMode.Dark, Preview: ChoicePreview.ForTheme(ThemeMode.Dark))
                },
                value => Save(s => s with { Theme = (ThemeMode)value }),
                preferVisualCards: true),
            new(
                AppResources.SettingsContrastTitle,
                current.Contrast,
                new Choice[]
                {
                    new(AppResources.ContrastSystem, ContrastMode.System, ShortTitle: AppResources.ContrastSystemShort, Preview: ChoicePreview.ForContrast(ContrastMode.System)),
                    new(AppResources.ContrastNormal, ContrastMode.Normal, Preview: ChoicePreview.ForContrast(ContrastMode.Normal)),
                    new(AppResources.ContrastHigh, ContrastMode.High, Preview: ChoicePreview.ForContrast(ContrastMode.High))
                },
                value => Save(s => s with { Contrast = (ContrastMode)value }),
                preferVisualCards: true),
            new(
                AppResources.SettingsSimpleViewTitle,
                current.SimpleView,
                new Choice[]
                {
                    new(AppResources.SimpleViewOff, false, Preview: ChoicePreview.ForStartPageLook(false)),
                    new(AppResources.SimpleViewOn, true, Preview: ChoicePreview.ForStartPageLook(true))
                },
                value => Save(s => s with { SimpleView = (bool)value }),
                AppResources.SettingsSimpleViewHint,
                preferVisualCards: true),
            new(
                AppResources.SettingsInteractionModeTitle,
                current.InteractionMode,
                new Choice[]
                {
                    new(AppResources.InteractionModeLongPressOnly, InteractionMode.LongPressOnly),
                    new(AppResources.InteractionModeBoth, InteractionMode.Both),
                    new(AppResources.InteractionModeButtonOnly, InteractionMode.ButtonOnly)
                },
                value => Save(s => s with { InteractionMode = (InteractionMode)value }),
                AppResources.SettingsInteractionModeHint)
        };

        // The color choice only exists where Material You does (Android 12+).
        if (dynamicColors.IsSupported)
        {
            groups.Add(new(
                AppResources.SettingsColorsTitle,
                current.UseDynamicColors,
                new Choice[]
                {
                    new(AppResources.ColorsDynamic, true),
                    new(AppResources.ColorsErinnerfant, false)
                },
                value => Save(s => s with { UseDynamicColors = (bool)value }),
                AppResources.SettingsColorsHint));
        }

        groups.Add(new(
            AppResources.SettingsTextScaleTitle,
            current.TextScale,
            new Choice[]
            {
                new(AppResources.TextScaleExtraSmall, TextScale.ExtraSmall, ShortTitle: AppResources.TextScaleExtraSmallShort, Preview: ChoicePreview.ForTextScale(TextScale.ExtraSmall)),
                new(AppResources.TextScaleSmall, TextScale.Small, ShortTitle: AppResources.TextScaleSmallShort, Preview: ChoicePreview.ForTextScale(TextScale.Small)),
                new(AppResources.TextScaleNormal, TextScale.Normal, ShortTitle: AppResources.TextScaleNormalShort, Preview: ChoicePreview.ForTextScale(TextScale.Normal)),
                new(AppResources.TextScaleLarge, TextScale.Large, ShortTitle: AppResources.TextScaleLargeShort, Preview: ChoicePreview.ForTextScale(TextScale.Large)),
                new(AppResources.TextScaleExtraLarge, TextScale.ExtraLarge, ShortTitle: AppResources.TextScaleExtraLargeShort, Preview: ChoicePreview.ForTextScale(TextScale.ExtraLarge))
            },
            value => Save(s => s with { TextScale = (TextScale)value }),
            preferVisualCards: true));

        groups.Add(new(
            AppResources.SettingsButtonPresentationTitle,
            current.ButtonPresentation,
            new Choice[]
            {
                new(AppResources.ButtonPresentationIconWithLabel, ButtonPresentation.IconWithLabel, Preview: ChoicePreview.ForButtonPresentation(ButtonPresentation.IconWithLabel)),
                new(AppResources.ButtonPresentationLargeIconWithLabel, ButtonPresentation.LargeIconWithLabel, Preview: ChoicePreview.ForButtonPresentation(ButtonPresentation.LargeIconWithLabel)),
                new(AppResources.ButtonPresentationTextOnly, ButtonPresentation.TextOnly, Preview: ChoicePreview.ForButtonPresentation(ButtonPresentation.TextOnly))
            },
            value => Save(s => s with { ButtonPresentation = (ButtonPresentation)value }),
            AppResources.SettingsButtonPresentationHint,
            preferVisualCards: true));

        groups.Add(new(
            AppResources.SettingsCardToneTitle,
            current.MuteCardTones,
            new Choice[]
            {
                new(AppResources.CardToneOn, false),
                new(AppResources.CardToneMuted, true)
            },
            value => Save(s => s with { MuteCardTones = (bool)value }),
            AppResources.SettingsCardToneHint));

        groups.Add(new(
            AppResources.SettingsHelpButtonTitle,
            current.HelpButtonStyle,
            new Choice[]
            {
                new(AppResources.HelpButtonProminent, HelpButtonStyle.Prominent, ShortTitle: AppResources.HelpButtonProminentShort, Preview: ChoicePreview.ForHelpButton(HelpButtonStyle.Prominent)),
                new(AppResources.HelpButtonCompact, HelpButtonStyle.Compact, ShortTitle: AppResources.HelpButtonCompactShort, Preview: ChoicePreview.ForHelpButton(HelpButtonStyle.Compact)),
                new(AppResources.HelpButtonHidden, HelpButtonStyle.Hidden, ShortTitle: AppResources.HelpButtonHiddenShort, Preview: ChoicePreview.ForHelpButton(HelpButtonStyle.Hidden))
            },
            value => Save(s => s with { HelpButtonStyle = (HelpButtonStyle)value }),
            AppResources.SettingsHelpButtonHint,
            preferVisualCards: true));

        groups.Add(new(
            AppResources.SettingsAutoReadGameInstructionsTitle,
            current.AutoReadGameInstructions,
            new Choice[]
            {
                new(AppResources.AutoReadGameInstructionsOff, false, Preview: ChoicePreview.ForReadAloud(false)),
                new(AppResources.AutoReadGameInstructionsOn, true, Preview: ChoicePreview.ForReadAloud(true))
            },
            value => Save(s => s with { AutoReadGameInstructions = (bool)value }),
            AppResources.SettingsAutoReadGameInstructionsHint,
            preferVisualCards: true));

        groups.Add(new(
            AppResources.SettingsTamagotchiTitle,
            current.ShowTamagotchi,
            new Choice[]
            {
                new(AppResources.TamagotchiShow, true, Preview: ChoicePreview.ForMascot(true)),
                new(AppResources.TamagotchiHide, false, Preview: ChoicePreview.ForMascot(false))
            },
            value => Save(s => s with { ShowTamagotchi = (bool)value }),
            AppResources.SettingsTamagotchiHint,
            preferVisualCards: true));

        groups.Add(new(
            AppResources.SettingsTamagotchiGrumpyTitle,
            current.TamagotchiAllowGrumpyMood,
            new Choice[]
            {
                new(AppResources.TamagotchiGrumpyAllowed, true),
                new(AppResources.TamagotchiGrumpyCapped, false)
            },
            value => Save(s => s with { TamagotchiAllowGrumpyMood = (bool)value }),
            AppResources.SettingsTamagotchiGrumpyHint));

        Groups = groups;
    }

    /// <summary>Gets the settings groups shown on the page.</summary>
    public IReadOnlyList<ChoiceGroupViewModel> Groups { get; }

    /// <summary>Gets the note about an enlarged system font, or <c>null</c> if the system font is not enlarged.</summary>
    public string? SystemFontHint { get; }

    /// <summary>Gets whether <see cref="SystemFontHint"/> is shown.</summary>
    public bool HasSystemFontHint => SystemFontHint is not null;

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
