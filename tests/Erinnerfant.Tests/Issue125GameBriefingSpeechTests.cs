using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Covers the optional automatic reading of game briefings and its setting (issue #125).</summary>
public class Issue125GameBriefingSpeechTests
{
    [Fact]
    public void AutoReadGameInstructions_IsOffByDefault()
    {
        Assert.False(new AppSettings().AutoReadGameInstructions);
        Assert.False(AppSettingsStorage.FromStoredValues(_ => null, NullLogger.Instance).AutoReadGameInstructions);
    }

    [Fact]
    public void AutoReadGameInstructions_OfOlderStoredSettings_IsOff()
    {
        var stored = new Dictionary<string, string>(AppSettingsStorage.ToStoredValues(new AppSettings()));
        stored.Remove(AppSettingsStorage.AutoReadGameInstructionsKey);

        var loaded = AppSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance);

        Assert.False(loaded.AutoReadGameInstructions);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AutoReadGameInstructions_RoundTripsThroughItsOwnKey(bool enabled)
    {
        var stored = AppSettingsStorage.ToStoredValues(new AppSettings(AutoReadGameInstructions: enabled));

        Assert.Equal(enabled ? "true" : "false", stored[AppSettingsStorage.AutoReadGameInstructionsKey]);
        var loaded = AppSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance);
        Assert.Equal(enabled, loaded.AutoReadGameInstructions);
    }

    [Fact]
    public void AppearanceSettings_OfferTheAutomaticReadingOffByDefaultAndSaveTheChoice()
    {
        var settings = new FakeSettingsService();
        var viewModel = new ViewModels.AppearanceSettingsViewModel(
            settings,
            new FakeDynamicColorProvider(),
            new FakeSystemAccessibilityService(),
            NullLogger<ViewModels.AppearanceSettingsViewModel>.Instance);

        var group = viewModel.Groups.Single(g => g.Title == AppResources.SettingsAutoReadGameInstructionsTitle);
        Assert.False((bool)group.Options.Single(o => o.IsSelected).Value);

        group.Options.Single(o => (bool)o.Value).SelectCommand.Execute(null);

        Assert.True(settings.Current.AutoReadGameInstructions);
    }
}
