using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public class KioskSettingsViewModelTests
{
    private readonly FakeSettingsService _settings = new();
    private readonly FakeKioskService _kiosk = new();
    private readonly FakeAdminSession _session = new();
    private readonly FakeDefaultDialerService _dialer = new();

    [Fact]
    public void BothOptions_StartOff()
    {
        var viewModel = CreateViewModel();

        Assert.False((bool)Selected(viewModel.StartGroup).Value);
        Assert.False((bool)Selected(viewModel.LauncherGroup).Value);
        Assert.False(viewModel.CanChooseHome);
        Assert.Equal(AppResources.KioskStartNowButton, viewModel.ToggleButtonText);
    }

    [Fact]
    public void ChoosingStartInKioskMode_SavesTheSetting()
    {
        var viewModel = CreateViewModel();

        Option(viewModel.StartGroup, true).SelectCommand.Execute(null);

        Assert.True(_settings.Current.StartInKioskMode);
        Assert.False(_settings.Current.EnableHomeLauncher);
    }

    [Fact]
    public void AllowingTheLauncher_SavesTheSettingAndOffersTheHomeAppChoice()
    {
        var viewModel = CreateViewModel();
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        Option(viewModel.LauncherGroup, true).SelectCommand.Execute(null);

        Assert.True(_settings.Current.EnableHomeLauncher);
        Assert.True(viewModel.CanChooseHome);
        Assert.Contains(nameof(KioskSettingsViewModel.CanChooseHome), changed);
    }

    [Fact]
    public void LockedAdminTier_KeepsTheSettings()
    {
        var viewModel = CreateViewModel();
        _session.IsAdminUnlocked = false;

        Option(viewModel.StartGroup, true).SelectCommand.Execute(null);

        Assert.False(_settings.Current.StartInKioskMode);
    }

    [Fact]
    public async Task Toggle_StartsAndEndsThePinning()
    {
        var viewModel = CreateViewModel();

        await viewModel.ToggleCommand.ExecuteAsync(null);

        Assert.True(viewModel.IsActive);
        Assert.Equal(AppResources.KioskStopNowButton, viewModel.ToggleButtonText);
        Assert.Equal(AppResources.KioskStatusActive, viewModel.StatusText);

        await viewModel.ToggleCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsActive);
        Assert.Equal(1, _kiosk.StartCalls);
        Assert.Equal(1, _kiosk.StopCalls);
    }

    [Fact]
    public async Task FailedToggle_ShowsAnError()
    {
        _kiosk.Succeeds = false;
        var viewModel = CreateViewModel();

        await viewModel.ToggleCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasError);
        Assert.False(viewModel.IsActive);
    }

    [Fact]
    public async Task Toggle_IsRefusedWhileTheAdminTierIsLocked()
    {
        var viewModel = CreateViewModel();
        _session.IsAdminUnlocked = false;

        await viewModel.ToggleCommand.ExecuteAsync(null);
        await viewModel.ChooseHomeCommand.ExecuteAsync(null);

        Assert.Equal(0, _kiosk.StartCalls);
        Assert.Equal(0, _kiosk.HomeSettingsOpened);
    }

    [Fact]
    public async Task ChooseHome_OpensTheHomeAppSettings()
    {
        _settings.Save(new AppSettings(EnableHomeLauncher: true));
        var viewModel = CreateViewModel();

        await viewModel.ChooseHomeCommand.ExecuteAsync(null);

        Assert.Equal(1, _kiosk.HomeSettingsOpened);
        Assert.False(viewModel.HasError);
    }

    [Fact]
    public void Refresh_ReadsTheDefaultHomeAppAgain()
    {
        var viewModel = CreateViewModel();
        Assert.Equal(AppResources.KioskHomeIsNotDefault, viewModel.HomeStatusText);

        _kiosk.IsDefaultHomeApp = true;
        viewModel.RefreshCommand.Execute(null);

        Assert.Equal(AppResources.KioskHomeIsDefault, viewModel.HomeStatusText);
    }

    [Fact]
    public void UnsupportedDevice_ShowsOnlyTheNote()
    {
        _kiosk.IsSupported = false;
        _settings.Save(new AppSettings(EnableHomeLauncher: true));

        var viewModel = CreateViewModel();

        Assert.True(viewModel.IsUnsupported);
        Assert.False(viewModel.CanChooseHome);
    }

    [Fact]
    public void Texts_AreGerman()
    {
        Assert.Equal("App beim Öffnen fixieren", AppResources.KioskStartTitle);
        Assert.Equal("Erinnerfant als Startbildschirm verwenden", AppResources.KioskLauncherTitle);
        Assert.Equal("Standard-Startbildschirm wählen", AppResources.KioskChooseHomeButton);
        Assert.Equal("Fixierung jetzt lösen", AppResources.KioskStopNowButton);
        Assert.Contains("App anheften", AppResources.KioskStartHint, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DefaultPhoneApp_CanBeSetHere()
    {
        var viewModel = CreateViewModel();
        Assert.True(viewModel.IsDialerRoleSupported);
        Assert.Equal(AppResources.KioskPhoneIsNotDefault, viewModel.DialerStatusText);
        Assert.Equal(AppResources.KioskPhoneSetButton, viewModel.DialerButtonText);
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        await viewModel.ChangeDefaultDialerCommand.ExecuteAsync(null);

        Assert.Equal(1, _dialer.Requests);
        Assert.Equal(AppResources.KioskPhoneIsDefault, viewModel.DialerStatusText);
        Assert.Equal(AppResources.KioskPhoneChangeButton, viewModel.DialerButtonText);
        Assert.Contains(nameof(KioskSettingsViewModel.DialerStatusText), changed);
    }

    [Fact]
    public async Task DefaultPhoneApp_IsChangedBackInTheSystemSettings()
    {
        _dialer.IsDefaultDialer = true;
        var viewModel = CreateViewModel();

        await viewModel.ChangeDefaultDialerCommand.ExecuteAsync(null);

        Assert.Equal(1, _dialer.SettingsOpened);
        Assert.Equal(0, _dialer.Requests);
    }

    [Fact]
    public async Task DefaultPhoneApp_NeedsTheAdminTier()
    {
        _session.IsAdminUnlocked = false;
        var viewModel = CreateViewModel();

        await viewModel.ChangeDefaultDialerCommand.ExecuteAsync(null);

        Assert.Equal(0, _dialer.Requests);
    }

    [Fact]
    public void DefaultPhoneApp_IsHiddenWithoutThePhoneRole()
    {
        _dialer.IsSupported = false;

        Assert.False(CreateViewModel().IsDialerRoleSupported);
    }

    private static ChoiceOptionViewModel Selected(ChoiceGroupViewModel group) => group.Options.Single(o => o.IsSelected);

    private static ChoiceOptionViewModel Option(ChoiceGroupViewModel group, bool value) =>
        group.Options.Single(o => (bool)o.Value == value);

    private KioskSettingsViewModel CreateViewModel() =>
        new(_settings, _kiosk, _dialer, _session, NullLogger<KioskSettingsViewModel>.Instance);
}
