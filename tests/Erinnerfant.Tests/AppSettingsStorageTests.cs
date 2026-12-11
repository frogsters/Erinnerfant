using Erinnerfant.Models;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public class AppSettingsStorageTests
{
    [Fact]
    public void EmptyStore_YieldsDefaultsWithDynamicColorsOn()
    {
        var settings = AppSettingsStorage.FromStoredValues(_ => null, NullLogger.Instance);

        Assert.Equal(new AppSettings(), settings);
        Assert.True(settings.UseDynamicColors);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Settings_RoundTripThroughStoredValues(bool useDynamicColors)
    {
        var settings = new AppSettings(ThemeMode.Dark, ContrastMode.High, TextScale.ExtraLarge, useDynamicColors);

        var stored = AppSettingsStorage.ToStoredValues(settings);
        var loaded = AppSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance);

        Assert.Equal(settings, loaded);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MuteCardTones_RoundTripsThroughItsOwnKey(bool muted)
    {
        var stored = AppSettingsStorage.ToStoredValues(new AppSettings(MuteCardTones: muted));

        Assert.Equal(muted ? "true" : "false", stored["settings.muteCardTones"]);
        var loaded = AppSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance);
        Assert.Equal(muted, loaded.MuteCardTones);
    }

    [Fact]
    public void SettingsWithoutTheCardToneKey_KeepTheToneOn()
    {
        var settings = AppSettingsStorage.FromStoredValues(
            key => key == AppSettingsStorage.TextScaleKey ? "Large" : null, NullLogger.Instance);

        Assert.False(settings.MuteCardTones);
    }

    [Fact]
    public void ToStoredValues_KeepsTheKeysOfEarlierVersions()
    {
        var stored = AppSettingsStorage.ToStoredValues(new AppSettings(TextScale: TextScale.Small, UseDynamicColors: false));

        Assert.Equal("System", stored["settings.theme"]);
        Assert.Equal("System", stored["settings.contrast"]);
        Assert.Equal("Small", stored["settings.textScale"]);
        Assert.Equal("false", stored["settings.dynamicColors"]);
    }

    [Fact]
    public void SettingsFromVersion14_LoadWithDynamicColorsOn()
    {
        var stored = new Dictionary<string, string>
        {
            ["settings.theme"] = "Light",
            ["settings.contrast"] = "High",
            ["settings.textScale"] = "Large"
        };

        var settings = AppSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance);

        Assert.Equal(new AppSettings(ThemeMode.Light, ContrastMode.High, TextScale.Large, UseDynamicColors: true), settings);
    }

    [Fact]
    public void ExtraSmall_IsStoredByNameAndLoadsAgain()
    {
        var stored = AppSettingsStorage.ToStoredValues(new AppSettings(TextScale: TextScale.ExtraSmall));

        Assert.Equal("ExtraSmall", stored["settings.textScale"]);
        var loaded = AppSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance);
        Assert.Equal(TextScale.ExtraSmall, loaded.TextScale);
    }

    [Theory]
    [InlineData("Small", TextScale.Small)]
    [InlineData("Normal", TextScale.Normal)]
    [InlineData("Large", TextScale.Large)]
    [InlineData("ExtraLarge", TextScale.ExtraLarge)]
    public void TextScalesOfEarlierVersions_KeepTheirMeaning(string stored, TextScale expected)
    {
        var settings = AppSettingsStorage.FromStoredValues(
            key => key == AppSettingsStorage.TextScaleKey ? stored : null, NullLogger.Instance);

        Assert.Equal(expected, settings.TextScale);
    }

    [Theory]
    [InlineData("settings.theme", "Sepia")]
    [InlineData("settings.contrast", "")]
    [InlineData("settings.textScale", "7")]
    [InlineData("settings.dynamicColors", "yes")]
    [InlineData("settings.dynamicColors", "True")]
    public void InvalidValues_FallBackToDefaults(string key, string value)
    {
        var settings = AppSettingsStorage.FromStoredValues(k => k == key ? value : null, NullLogger.Instance);

        Assert.Equal(new AppSettings(), settings);
    }

    [Theory]
    [InlineData(true, "true")]
    [InlineData(false, "false")]
    public void Flags_RoundTrip(bool value, string expected)
    {
        Assert.Equal(expected, SettingsValueParser.ToStoredValue(value));
        Assert.True(SettingsValueParser.TryParseFlag(expected, out var parsed));
        Assert.Equal(value, parsed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("TRUE")]
    public void TryParseFlag_RejectsUnknownValues(string? stored)
    {
        Assert.False(SettingsValueParser.TryParseFlag(stored, out _));
    }

    [Fact]
    public void EvaluationThresholds_DefaultToSixtySecondsFiveMinutesAndTwoKilometers()
    {
        var settings = AppSettingsStorage.FromStoredValues(_ => null, NullLogger.Instance);

        Assert.Equal(60, settings.MinimumCallSeconds);
        Assert.Equal(5, settings.MinimumTripMinutes);
        Assert.Equal(2000, settings.MinimumTripMeters);
    }

    [Fact]
    public void EvaluationThresholds_RoundTripThroughTheirOwnKeys()
    {
        var settings = new AppSettings(MinimumCallSeconds: 30, MinimumTripMinutes: 10, MinimumTripMeters: 3000);
        var stored = AppSettingsStorage.ToStoredValues(settings);

        Assert.Equal("30", stored[AppSettingsStorage.MinimumCallSecondsKey]);
        Assert.Equal("10", stored[AppSettingsStorage.MinimumTripMinutesKey]);
        Assert.Equal("3000", stored[AppSettingsStorage.MinimumTripMetersKey]);
        Assert.Equal(settings, AppSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance));
    }

    [Theory]
    [InlineData(AppSettingsStorage.MinimumCallSecondsKey, "29")]
    [InlineData(AppSettingsStorage.MinimumCallSecondsKey, "abc")]
    [InlineData(AppSettingsStorage.MinimumCallSecondsKey, "1e3")]
    [InlineData(AppSettingsStorage.MinimumTripMinutesKey, "0")]
    [InlineData(AppSettingsStorage.MinimumTripMetersKey, "99")]
    public void EvaluationThresholds_OutOfRange_FallBackToDefaults(string key, string value)
    {
        var settings = AppSettingsStorage.FromStoredValues(k => k == key ? value : null, NullLogger.Instance);

        Assert.Equal(new AppSettings(), settings);
    }

    [Theory]
    [InlineData(true, HelpButtonStyle.Compact, "true", "Compact")]
    [InlineData(false, HelpButtonStyle.Hidden, "false", "Hidden")]
    [InlineData(true, HelpButtonStyle.Prominent, "true", "Prominent")]
    public void DashboardSettings_RoundTripThroughTheirOwnKeys(bool simpleView, HelpButtonStyle style, string storedFlag, string storedStyle)
    {
        var stored = AppSettingsStorage.ToStoredValues(new AppSettings(SimpleView: simpleView, HelpButtonStyle: style));

        Assert.Equal(storedFlag, stored["settings.simpleView"]);
        Assert.Equal(storedStyle, stored["settings.helpButtonStyle"]);
        var loaded = AppSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance);
        Assert.Equal(simpleView, loaded.SimpleView);
        Assert.Equal(style, loaded.HelpButtonStyle);
    }

    [Fact]
    public void SettingsWithoutTheDashboardKeys_KeepTheDecorationsAndTheProminentHelpButton()
    {
        var stored = new Dictionary<string, string> { ["settings.theme"] = "Dark" };

        var settings = AppSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance);

        Assert.False(settings.SimpleView);
        Assert.Equal(HelpButtonStyle.Prominent, settings.HelpButtonStyle);
    }

    [Theory]
    [InlineData("Loud")]
    [InlineData("7")]
    public void InvalidHelpButtonStyle_FallsBackToProminent(string stored)
    {
        var settings = AppSettingsStorage.FromStoredValues(
            key => key == AppSettingsStorage.HelpButtonStyleKey ? stored : null,
            NullLogger.Instance);

        Assert.Equal(HelpButtonStyle.Prominent, settings.HelpButtonStyle);
    }

    [Fact]
    public void KioskSettings_AreOffByDefaultAndForSettingsOfEarlierVersions()
    {
        var settings = AppSettingsStorage.FromStoredValues(
            key => key == AppSettingsStorage.HelpButtonStyleKey ? "Compact" : null, NullLogger.Instance);

        Assert.False(new AppSettings().StartInKioskMode);
        Assert.False(new AppSettings().EnableHomeLauncher);
        Assert.False(settings.StartInKioskMode);
        Assert.False(settings.EnableHomeLauncher);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void KioskSettings_RoundTripThroughTheirOwnKeys(bool startInKioskMode, bool enableHomeLauncher)
    {
        var stored = AppSettingsStorage.ToStoredValues(
            new AppSettings(StartInKioskMode: startInKioskMode, EnableHomeLauncher: enableHomeLauncher));

        Assert.Equal(startInKioskMode ? "true" : "false", stored["settings.startInKioskMode"]);
        Assert.Equal(enableHomeLauncher ? "true" : "false", stored["settings.enableHomeLauncher"]);
        var loaded = AppSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance);
        Assert.Equal(startInKioskMode, loaded.StartInKioskMode);
        Assert.Equal(enableHomeLauncher, loaded.EnableHomeLauncher);
    }

    [Theory]
    [InlineData(AppSettingsStorage.StartInKioskModeKey)]
    [InlineData(AppSettingsStorage.EnableHomeLauncherKey)]
    public void InvalidKioskValues_KeepTheKioskModeOff(string key)
    {
        var settings = AppSettingsStorage.FromStoredValues(k => k == key ? "maybe" : null, NullLogger.Instance);

        Assert.False(settings.StartInKioskMode);
        Assert.False(settings.EnableHomeLauncher);
    }

    [Fact]
    public void TamagotchiSettings_ShowTheElephantOnTheMeadowByDefaultAndForSettingsOfEarlierVersions()
    {
        var settings = AppSettingsStorage.FromStoredValues(
            key => key == AppSettingsStorage.HelpButtonStyleKey ? "Compact" : null, NullLogger.Instance);

        Assert.True(settings.ShowTamagotchi);
        Assert.Equal(TamagotchiScene.Meadow, settings.TamagotchiScene);
        Assert.True(settings.TamagotchiAllowGrumpyMood);
        Assert.Equal(settings with { HelpButtonStyle = HelpButtonStyle.Prominent }, new AppSettings());
    }

    [Theory]
    [InlineData(false, TamagotchiScene.Desert, false, "false", "Desert")]
    [InlineData(true, TamagotchiScene.Meadow, false, "true", "Meadow")]
    [InlineData(false, TamagotchiScene.Meadow, true, "false", "Meadow")]
    public void TamagotchiSettings_RoundTripThroughTheirOwnKeys(
        bool show, TamagotchiScene scene, bool allowGrumpy, string storedShow, string storedScene)
    {
        var stored = AppSettingsStorage.ToStoredValues(
            new AppSettings(ShowTamagotchi: show, TamagotchiScene: scene, TamagotchiAllowGrumpyMood: allowGrumpy));

        Assert.Equal(storedShow, stored["settings.showTamagotchi"]);
        Assert.Equal(storedScene, stored["settings.tamagotchiScene"]);
        Assert.Equal(allowGrumpy ? "true" : "false", stored["settings.tamagotchiAllowGrumpyMood"]);
        var loaded = AppSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance);
        Assert.Equal(show, loaded.ShowTamagotchi);
        Assert.Equal(scene, loaded.TamagotchiScene);
        Assert.Equal(allowGrumpy, loaded.TamagotchiAllowGrumpyMood);
    }

    [Theory]
    [InlineData(AppSettingsStorage.ShowTamagotchiKey, "maybe")]
    [InlineData(AppSettingsStorage.TamagotchiSceneKey, "Jungle")]
    [InlineData(AppSettingsStorage.TamagotchiSceneKey, "7")]
    [InlineData(AppSettingsStorage.TamagotchiAllowGrumpyMoodKey, "")]
    public void InvalidTamagotchiValues_FallBackToTheDefaults(string key, string value)
    {
        var settings = AppSettingsStorage.FromStoredValues(k => k == key ? value : null, NullLogger.Instance);

        Assert.Equal(new AppSettings(), settings);
    }
}
