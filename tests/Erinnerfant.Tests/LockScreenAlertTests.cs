using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Power;

namespace Erinnerfant.Tests;

/// <summary>Lock screen notifications, Doze wake-ups and battery optimization (issue #33).</summary>
public class LockScreenAlertTests
{
    [Theory]
    [InlineData(true, true, false, true)]
    [InlineData(true, false, false, false)]
    [InlineData(true, true, true, false)]
    [InlineData(true, false, true, false)]
    [InlineData(false, true, false, false)]
    public void ForegroundRequiresVisibleUnlockedScreen(bool process, bool interactive, bool locked, bool expected) =>
        Assert.Equal(expected, CardAlertForegroundPolicy.IsAppInForeground(process, interactive, locked));

    [Fact]
    public void AndroidForegroundCheckUsesScreenAndKeyguard()
    {
        var source = Read("Platforms", "Android", "Services", "Cards", "AndroidCardAlertService.cs");
        Assert.Contains("CardAlertForegroundPolicy.IsAppInForeground", source);
        Assert.Contains("IsInteractive", source);
        Assert.Contains("IsKeyguardLocked", source);
    }

    [Fact]
    public void ManifestDeclaresWakeLockButNoBatteryExemptionRequest()
    {
        var manifest = Read("Platforms", "Android", "AndroidManifest.xml");
        Assert.Contains("android.permission.WAKE_LOCK", manifest);
        Assert.DoesNotContain("REQUEST_IGNORE_BATTERY_OPTIMIZATIONS", manifest);
    }

    [Fact]
    public void BatteryButtonOpensTheSettingsListWithoutPermission()
    {
        var source = Read("Platforms", "Android", "Services", "Power", "AndroidBatteryOptimizationService.cs");
        Assert.Contains("ActionIgnoreBatteryOptimizationSettings", source);
        Assert.DoesNotContain("ActionRequestIgnoreBatteryOptimizations", source);
    }

    [Fact]
    public void AlarmWakesInDozeAndReleasesWakeLock()
    {
        var scheduler = Read("Platforms", "Android", "Services", "Proactive", "ProactiveAlarmScheduler.cs");
        var receiver = Read("Platforms", "Android", "Services", "Proactive", "ProactiveAlarmReceiver.cs");
        Assert.Contains("SetAndAllowWhileIdle", scheduler);
        Assert.Contains("AlarmType.RtcWakeup", scheduler);
        Assert.Contains("WakeLockFlags.Partial", receiver);
        Assert.Contains("FromSeconds(15)", receiver);
        var finallyIndex = receiver.IndexOf("finally", StringComparison.Ordinal);
        Assert.True(finallyIndex > 0);
        Assert.Contains("wakeLock.Release()", receiver[finallyIndex..]);
        Assert.Contains("ScheduleNext", receiver[finallyIndex..]);
    }

    [Fact]
    public async Task UnsupportedBatteryOptimizationNeedsNoExemption()
    {
        var service = new UnsupportedBatteryOptimizationService();
        Assert.False(service.IsSupported);
        Assert.True(service.IsIgnoringBatteryOptimizations());
        await service.OpenOptimizationSettingsAsync();
    }

    [Fact]
    public void SettingsShowBatteryOptimizationRow()
    {
        var page = Read("Views", "ProactiveSettingsPage.xaml");
        Assert.Contains("BatteryOptimizationTitle", page);
        Assert.Contains("RequestBatteryExemptionCommand", page);
        Assert.Contains("BatteryStatusText", page);
        var code = Read("Views", "ProactiveSettingsPage.xaml.cs");
        Assert.Contains("RefreshBatteryStatusCommand", code);
    }

    private static string Read(params string[] parts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Erinnerfant.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return File.ReadAllText(Path.Combine([directory.FullName, .. parts]));
    }
}
