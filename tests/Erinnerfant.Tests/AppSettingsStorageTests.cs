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
}
