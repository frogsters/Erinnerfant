using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Guards the three steps of the setup assistant and what it stores at the end (issue #117).</summary>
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
    public void FirstStart_BeginsWithThePersonalStepAndTheDefaultChoices()
    {
        var setup = CreateSetup();

        Assert.True(setup.IsPersonalStep);
        Assert.False(setup.CanGoBack);
        Assert.Equal("Schritt 1 von 3", setup.StepCaption);
        Assert.Equal(DisplayPackage.LightlySupported, setup.Package);
        Assert.Equal(HomeScreenMode.None, setup.HomeScreenMode);
        Assert.False(setup.IsFineTuned);
    }

    [Fact]
    public void Packages_AreOfferedFromStillFitToStronglySupported()
    {
        var setup = CreateSetup();

        Assert.Equal(
            ["Noch fit", "Leicht unterstützt", "Deutlich unterstützt", "Stark unterstützt"],
            setup.PackageGroup.Options.Select(o => o.Title));
        Assert.Equal(4, setup.HomeScreenGroup.Options.Count);
    }

    [Fact]
    public async Task Back_KeepsTheChoicesMadeSoFar()
    {
        var setup = CreateSetup();
        await CompletePersonalStepAsync(setup);
        Select(setup.PackageGroup, DisplayPackage.StronglySupported);

        await setup.NextCommand.ExecuteAsync(null);
        Assert.True(setup.IsHomeScreenStep);
        Assert.Equal("Fertig", setup.NextButtonText);
        Assert.True(setup.TryGoBack());
        Assert.True(setup.TryGoBack());
        Assert.False(setup.TryGoBack());

        Assert.True(setup.IsPersonalStep);
        Assert.Equal(DisplayPackage.StronglySupported, setup.Package);
        Assert.Equal("Maria", setup.UserName);
    }

    [Fact]
    public async Task Finish_StoresThePackageAndTheHomeScreenModeAndOpensTheStartPage()
    {
        var setup = CreateSetup();
        await CompletePersonalStepAsync(setup);
        Select(setup.PackageGroup, DisplayPackage.ClearlySupported);
        await setup.NextCommand.ExecuteAsync(null);
        Select(setup.HomeScreenGroup, HomeScreenMode.Kiosk);

        await setup.NextCommand.ExecuteAsync(null);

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
        await CompletePersonalStepAsync(setup);
        await setup.NextCommand.ExecuteAsync(null);
        Select(setup.HomeScreenGroup, HomeScreenMode.LauncherAndKiosk);

        await setup.NextCommand.ExecuteAsync(null);

        Assert.Equal(1, _kiosk.HomeSettingsOpened);
        Assert.True(_kiosk.StartRequested);
        Assert.Equal(0, _kiosk.StartCalls);
    }

    [Fact]
    public async Task Launcher_DoesNotAskAgainWhenErinnerfantIsAlreadyTheHomeApp()
    {
        _kiosk.IsDefaultHomeApp = true;
        var setup = CreateSetup();
        await CompletePersonalStepAsync(setup);
        await setup.NextCommand.ExecuteAsync(null);
        Select(setup.HomeScreenGroup, HomeScreenMode.Launcher);

        await setup.NextCommand.ExecuteAsync(null);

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
        await CompletePersonalStepAsync(setup);
        await setup.NextCommand.ExecuteAsync(null);
        Select(setup.HomeScreenGroup, HomeScreenMode.None);

        await setup.NextCommand.ExecuteAsync(null);

        Assert.False(_settings.Current.StartInKioskMode);
        Assert.Equal(1, _kiosk.StopCalls);
    }

    [Fact]
    public void Rerun_PreselectsTheCurrentPackageOrFlagsFineTunedSettings()
    {
        _settings.Save(SetupPresets.ApplyPackage(new AppSettings(), DisplayPackage.StillFit));
        Assert.Equal(DisplayPackage.StillFit, CreateSetup().Package);

        _settings.Save(_settings.Current with { TextScale = TextScale.ExtraSmall });
        Assert.True(CreateSetup().IsFineTuned);
    }

    [Fact]
    public async Task LeavingHalfway_StoresNothing()
    {
        var setup = CreateSetup();
        await CompletePersonalStepAsync(setup);
        Select(setup.PackageGroup, DisplayPackage.StronglySupported);
        await setup.NextCommand.ExecuteAsync(null);

        Assert.Null(await _db.People.GetPrimaryPersonAsync());
        Assert.Equal(new AppSettings(), _settings.Current);
        Assert.Empty(_navigation.Visited);
    }

    private static void Select(ChoiceGroupViewModel group, object value) =>
        group.Options.Single(o => o.Value.Equals(value)).SelectCommand.Execute(null);

    private static async Task CompletePersonalStepAsync(SetupViewModel setup)
    {
        setup.UserName = "Maria";
        setup.BirthDate = new DateTime(1948, 3, 1);
        await setup.NextCommand.ExecuteAsync(null);
        Assert.True(setup.IsPackageStep);
    }

    private SetupViewModel CreateSetup() =>
        new(_db.People, _settings, _kiosk, _navigation, _time, NullLogger<SetupViewModel>.Instance);
}
