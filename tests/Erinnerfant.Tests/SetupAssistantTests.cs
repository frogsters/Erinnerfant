using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Guards the 7-step caregiver setup assistant and what it stores at the end (issues #117, #129).</summary>
public sealed class SetupAssistantTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);
    private readonly TestDatabase _db = new();
    private readonly ManualTimeProvider _time = new(Now);
    private readonly FakeSettingsService _settings = new();
    private readonly FakeKioskService _kiosk = new();
    private readonly FakeNavigation _navigation = new();

    public Task InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public void FirstStart_BeginsWithTheWelcomeStepAndTheDefaultChoices()
    {
        var setup = CreateSetup();

        Assert.True(setup.IsWelcomeStep);
        Assert.False(setup.CanGoBack);
        Assert.Equal("Schritt 1 von 7", setup.StepCaption);
        Assert.Equal(5, setup.CapabilityAreas.Count);
        Assert.Equal(4, setup.HomeScreenCards.Count);
        Assert.Equal(HomeScreenMode.None, setup.HomeScreenMode);
    }

    [Fact]
    public async Task Back_KeepsTheChoicesMadeSoFar()
    {
        var setup = CreateSetup();
        await AdvanceToCapabilitiesAsync(setup);
        setup.CapabilityAreas[0].Select(CapabilityLevel.StrongSupport); // Vision

        await setup.AcceptCapabilitiesCommand.ExecuteAsync(null);
        Assert.True(setup.IsHomeScreenStep);

        Assert.True(setup.TryGoBack()); // Capabilities
        Assert.True(setup.TryGoBack()); // Personal
        Assert.True(setup.TryGoBack()); // Welcome
        Assert.False(setup.TryGoBack());

        Assert.True(setup.IsWelcomeStep);
        Assert.Equal(CapabilityLevel.StrongSupport, setup.CapabilityProfile.Vision);
        Assert.Equal("Maria", setup.UserName);
    }

    [Fact]
    public async Task Finish_StoresTheCapabilityProfileAndHomeScreenModeAndOpensTheStartPage()
    {
        var setup = CreateSetup();
        await AdvanceToCapabilitiesAsync(setup);
        setup.CapabilityAreas[0].Select(CapabilityLevel.SomeSupport);   // Vision -> Large
        setup.CapabilityAreas[3].Select(CapabilityLevel.StrongSupport); // Memory -> SimpleView + ButtonOnly
        await setup.AcceptCapabilitiesCommand.ExecuteAsync(null);
        SelectHomeScreen(setup, HomeScreenMode.Kiosk);

        await FinishFromHomeScreenAsync(setup);

        Assert.Equal(TextScale.Large, _settings.Current.TextScale);
        Assert.True(_settings.Current.SimpleView);
        Assert.Equal(InteractionMode.ButtonOnly, _settings.Current.InteractionMode);
        Assert.True(_settings.Current.StartInKioskMode);
        Assert.False(_settings.Current.EnableHomeLauncher);
        Assert.Equal("Maria", (await _db.People.GetPrimaryPersonAsync())!.Name);
        Assert.Equal(Routes.Main, Assert.Single(_navigation.Visited));
        Assert.Equal(1, _kiosk.StartCalls);
        Assert.Equal(0, _kiosk.HomeSettingsOpened);
    }

    [Fact]
    public async Task LauncherAndKiosk_OpenTheHomeChoiceAndPinOnTheReturn()
    {
        var setup = CreateSetup();
        await AdvanceToCapabilitiesAsync(setup);
        await setup.AcceptCapabilitiesCommand.ExecuteAsync(null);
        SelectHomeScreen(setup, HomeScreenMode.LauncherAndKiosk);

        await FinishFromHomeScreenAsync(setup);

        Assert.Equal(1, _kiosk.HomeSettingsOpened);
        Assert.True(_kiosk.StartRequested);
        Assert.Equal(0, _kiosk.StartCalls);
    }

    [Fact]
    public async Task Launcher_DoesNotAskAgainWhenErinnerfantIsAlreadyTheHomeApp()
    {
        _kiosk.IsDefaultHomeApp = true;
        var setup = CreateSetup();
        await AdvanceToCapabilitiesAsync(setup);
        await setup.AcceptCapabilitiesCommand.ExecuteAsync(null);
        SelectHomeScreen(setup, HomeScreenMode.Launcher);

        await FinishFromHomeScreenAsync(setup);

        Assert.True(_settings.Current.EnableHomeLauncher);
        Assert.Equal(0, _kiosk.HomeSettingsOpened);
        Assert.Equal(0, _kiosk.StartCalls);
    }

    [Fact]
    public async Task Neither_EndsAnActivePinning()
    {
        _settings.Save(new AppSettings(StartInKioskMode: true));
        _kiosk.LockState = KioskLockState.Pinned;
        var setup = CreateSetup();
        Assert.Equal(HomeScreenMode.Kiosk, setup.HomeScreenMode);
        await AdvanceToCapabilitiesAsync(setup);
        await setup.AcceptCapabilitiesCommand.ExecuteAsync(null);
        SelectHomeScreen(setup, HomeScreenMode.None);

        await FinishFromHomeScreenAsync(setup);

        Assert.False(_settings.Current.StartInKioskMode);
        Assert.Equal(1, _kiosk.StopCalls);
    }

    [Fact]
    public async Task LeavingHalfway_StoresNothing()
    {
        var setup = CreateSetup();
        await AdvanceToCapabilitiesAsync(setup);
        setup.CapabilityAreas[0].Select(CapabilityLevel.StrongSupport);
        await setup.AcceptCapabilitiesCommand.ExecuteAsync(null);

        Assert.Null(await _db.People.GetPrimaryPersonAsync());
        Assert.Equal(new AppSettings(), _settings.Current);
        Assert.Empty(_navigation.Visited);
    }

    private static void SelectHomeScreen(SetupViewModel setup, HomeScreenMode mode) =>
        setup.HomeScreenCards.Single(c => c.Mode == mode).SelectCommand.Execute(null);

    private static async Task AdvanceToCapabilitiesAsync(SetupViewModel setup)
    {
        await setup.NextCommand.ExecuteAsync(null); // 1 -> 2
        Assert.True(setup.IsPersonalStep);
        setup.UserName = "Maria";
        setup.BirthDate = new DateTime(1948, 3, 1);
        await setup.NextCommand.ExecuteAsync(null); // 2 -> 3
        Assert.True(setup.IsCapabilitiesStep);
    }

    private static async Task FinishFromHomeScreenAsync(SetupViewModel setup)
    {
        await setup.NextCommand.ExecuteAsync(null); // 4 -> 5
        await setup.NextCommand.ExecuteAsync(null); // 5 -> 6
        await setup.NextCommand.ExecuteAsync(null); // 6 -> 7
        await setup.NextCommand.ExecuteAsync(null); // 7 -> finish
    }

    private SetupViewModel CreateSetup() =>
        new(_db.People, _settings, _kiosk, _navigation, _time, NullLogger<SetupViewModel>.Instance);
}
