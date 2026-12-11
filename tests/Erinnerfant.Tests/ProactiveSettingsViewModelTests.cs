using System.Globalization;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Proactive;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public class ProactiveSettingsViewModelTests
{
    private readonly FakeSettingsService _settings = new();
    private readonly FakeNavigation _navigation = new();
    private readonly FakeAdminSession _session = new();

    [Fact]
    public void Groups_ShowTheStoredValuesWithSixtySecondsAsDefault()
    {
        var viewModel = CreateViewModel();

        Assert.Equal(3, viewModel.Groups.Count);
        Assert.Equal("60 Sekunden", Selected(viewModel.Groups[0]));
        Assert.Equal("5 Minuten", Selected(viewModel.Groups[1]));
        Assert.Equal("2 km", Selected(viewModel.Groups[2]));
        Assert.Equal("30 Sekunden", viewModel.Groups[0].Options[0].Title);
    }

    [Fact]
    public void ChoosingThirtySeconds_SavesTheMinimumCallDuration()
    {
        var viewModel = CreateViewModel();

        Choose(viewModel.Groups[0], "30 Sekunden");

        Assert.Equal(30, _settings.Current.MinimumCallSeconds);
    }

    [Fact]
    public void ChoosingTripThresholds_SavesMinutesAndMeters()
    {
        var viewModel = CreateViewModel();

        Choose(viewModel.Groups[1], "10 Minuten");
        Choose(viewModel.Groups[2], "3 km");

        Assert.Equal(10, _settings.Current.MinimumTripMinutes);
        Assert.Equal(3000, _settings.Current.MinimumTripMeters);
    }

    [Fact]
    public void AStoredValueOutsideThePresets_StaysSelectable()
    {
        _settings.Save(_settings.Current with { MinimumTripMeters = 2500 });
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-AT");
        try
        {
            var viewModel = CreateViewModel();

            Assert.Equal("2,5 km", Selected(viewModel.Groups[2]));
            Assert.Equal(5, viewModel.Groups[2].Options.Count);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public void Choices_AreNotSavedWhileTheAdminTierIsLocked()
    {
        var viewModel = CreateViewModel();
        _session.IsAdminUnlocked = false;

        Choose(viewModel.Groups[0], "30 Sekunden");

        Assert.Equal(60, _settings.Current.MinimumCallSeconds);
    }

    [Fact]
    public void RulesText_NamesTheBudgetAndTheQuietHours()
    {
        var text = CreateViewModel().RulesText;

        Assert.Contains("1 Hinweis pro Stunde", text);
        Assert.Contains("4 Hinweise am Tag", text);
        Assert.Contains("21:00", text);
        Assert.Contains("08:00", text);
    }

    [Fact]
    public async Task OpenRecords_NavigatesToTheScoringRecords()
    {
        await CreateViewModel().OpenRecordsCommand.ExecuteAsync(null);

        Assert.Equal(Routes.ScoringRecords, Assert.Single(_navigation.Pushed).Route);
    }

    [Fact]
    public void Texts_AreGerman()
    {
        Assert.Equal("Hinweise", AppResources.SettingsTileProactive);
        Assert.Equal("Mindestdauer eines Anrufs", AppResources.SettingsMinimumCallTitle);
    }

    private static string Selected(ChoiceGroupViewModel group) => group.Options.Single(o => o.IsSelected).Title;

    private static void Choose(ChoiceGroupViewModel group, string title) =>
        group.Options.Single(o => o.Title == title).SelectCommand.Execute(null);

    private ProactiveSettingsViewModel CreateViewModel() => new(
        _settings, _navigation, new ProactiveWorkerOptions(), _session, NullLogger<ProactiveSettingsViewModel>.Instance);
}
