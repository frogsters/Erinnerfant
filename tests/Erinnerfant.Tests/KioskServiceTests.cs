using Erinnerfant.Models;
using Erinnerfant.Services.Kiosk;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public class KioskServiceTests
{
    private readonly FakeSettingsService _settings = new();
    private readonly FakeKioskPlatform _platform = new();

    [Fact]
    public void Resume_WithTheSettingOff_NeverPins()
    {
        var kiosk = CreateService();

        kiosk.OnAppResumed();
        kiosk.OnAppResumed();

        Assert.Equal(0, _platform.StartCalls);
        Assert.False(kiosk.IsActive);
    }

    [Fact]
    public void FirstResume_WithTheSettingOn_PinsTheApp()
    {
        _settings.Save(new AppSettings(StartInKioskMode: true));
        var kiosk = CreateService();

        kiosk.OnAppResumed();

        Assert.Equal(1, _platform.StartCalls);
        Assert.Equal(KioskLockState.Pinned, kiosk.LockState);
    }

    [Fact]
    public void DeclinedPinning_IsNotAskedForAgainInTheSameSession()
    {
        _settings.Save(new AppSettings(StartInKioskMode: true));
        _platform.ConfirmsPinning = false;
        var kiosk = CreateService();

        kiosk.OnAppResumed();
        kiosk.OnAppResumed();
        kiosk.OnAppResumed();

        Assert.Equal(1, _platform.StartCalls);
    }

    [Fact]
    public void RequestedStart_PinsOnTheNextResumeOnly()
    {
        var kiosk = CreateService();
        kiosk.OnAppResumed();

        kiosk.RequestStartOnNextResume();
        kiosk.OnAppResumed();
        _platform.LockState = KioskLockState.Inactive;
        kiosk.OnAppResumed();

        Assert.Equal(1, _platform.StartCalls);
    }

    [Fact]
    public void UnpinnedByTheUser_StaysUnpinnedUntilTheNextStart()
    {
        _settings.Save(new AppSettings(StartInKioskMode: true));
        var kiosk = CreateService();
        kiosk.OnAppResumed();

        _platform.LockState = KioskLockState.Inactive;
        kiosk.OnAppResumed();

        Assert.Equal(1, _platform.StartCalls);
    }

    [Fact]
    public void AlreadyPinned_IsNotRequestedAgain()
    {
        _settings.Save(new AppSettings(StartInKioskMode: true));
        _platform.LockState = KioskLockState.Locked;
        var kiosk = CreateService();

        kiosk.OnAppResumed();

        Assert.Equal(0, _platform.StartCalls);
        Assert.True(kiosk.TryStart());
        Assert.Equal(0, _platform.StartCalls);
    }

    [Fact]
    public void ExternalApp_PausesThePinningAndOffersItAgainOnReturn()
    {
        var kiosk = CreateService();
        kiosk.TryStart();

        kiosk.PrepareForExternalApp();

        Assert.Equal(1, _platform.StopCalls);
        Assert.False(kiosk.IsActive);

        kiosk.OnAppResumed();

        Assert.Equal(2, _platform.StartCalls);
        Assert.True(kiosk.IsActive);
    }

    [Fact]
    public void ExternalApp_WithoutPinning_ChangesNothing()
    {
        var kiosk = CreateService();

        kiosk.PrepareForExternalApp();
        kiosk.OnAppResumed();

        Assert.Equal(0, _platform.StopCalls);
        Assert.Equal(0, _platform.StartCalls);
    }

    [Fact]
    public void TryStop_EndsThePinningAndCancelsAPendingStart()
    {
        _settings.Save(new AppSettings(StartInKioskMode: true));
        var kiosk = CreateService();
        kiosk.OnAppResumed();

        Assert.True(kiosk.TryStop());
        kiosk.OnAppResumed();

        Assert.False(kiosk.IsActive);
        Assert.Equal(1, _platform.StartCalls);
    }

    [Fact]
    public void TurningTheSettingOff_CancelsThePendingStart()
    {
        _settings.Save(new AppSettings(StartInKioskMode: true));
        var kiosk = CreateService();

        _settings.Save(new AppSettings(StartInKioskMode: false));
        kiosk.OnAppResumed();

        Assert.Equal(0, _platform.StartCalls);
    }

    [Fact]
    public void PlatformFailures_AreLoggedAndReportedInsteadOfThrown()
    {
        _settings.Save(new AppSettings(StartInKioskMode: true, EnableHomeLauncher: true));
        _platform.Failure = new InvalidOperationException("Screen pinning is disabled");
        var kiosk = CreateService();

        kiosk.OnAppResumed();

        Assert.False(kiosk.TryStart());
        Assert.False(kiosk.TryOpenHomeSettings());
        _platform.LockState = KioskLockState.Pinned;
        Assert.False(kiosk.TryStop());
        kiosk.PrepareForExternalApp();
    }

    [Fact]
    public void FirstResume_AlignsTheHomeLauncherWithTheSettingOnce()
    {
        _settings.Save(new AppSettings(EnableHomeLauncher: true));
        var kiosk = CreateService();

        kiosk.OnAppResumed();
        _platform.IsHomeLauncherEnabled = false;
        kiosk.OnAppResumed();

        Assert.Equal(1, _platform.LauncherChanges);
    }

    [Fact]
    public void HomeLauncher_FollowsTheSetting()
    {
        var kiosk = CreateService();
        kiosk.OnAppResumed();

        _settings.Save(new AppSettings(EnableHomeLauncher: true));
        Assert.True(_platform.IsHomeLauncherEnabled);

        _settings.Save(new AppSettings(EnableHomeLauncher: false));
        Assert.False(_platform.IsHomeLauncherEnabled);
        Assert.Equal(2, _platform.LauncherChanges);
    }

    [Fact]
    public void HomeLauncher_StaysDisabledByDefault()
    {
        var kiosk = CreateService();

        kiosk.OnAppResumed();

        Assert.Equal(0, _platform.LauncherChanges);
        Assert.False(_platform.IsHomeLauncherEnabled);
    }

    [Fact]
    public void OpeningTheHomeSettings_PausesThePinningFirst()
    {
        var kiosk = CreateService();
        kiosk.TryStart();

        Assert.True(kiosk.TryOpenHomeSettings());

        Assert.Equal(1, _platform.HomeSettingsOpened);
        Assert.Equal(1, _platform.StopCalls);
    }

    [Fact]
    public void UnsupportedPlatform_DoesNothing()
    {
        _settings.Save(new AppSettings(StartInKioskMode: true, EnableHomeLauncher: true));
        var kiosk = new KioskService(_settings, new UnsupportedKioskPlatform(), NullLogger<KioskService>.Instance);

        kiosk.OnAppResumed();

        Assert.False(kiosk.IsSupported);
        Assert.False(kiosk.TryStart());
        Assert.True(kiosk.TryStop());
        Assert.False(kiosk.TryOpenHomeSettings());
        Assert.False(kiosk.IsActive);
    }

    private KioskService CreateService() => new(_settings, _platform, NullLogger<KioskService>.Instance);
}
