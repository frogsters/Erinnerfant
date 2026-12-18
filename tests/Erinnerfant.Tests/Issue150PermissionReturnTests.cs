using Erinnerfant.Services.Security;

namespace Erinnerfant.Tests;

/// <summary>
/// Returning from an Android permission dialog, role request or system settings page leads back to the settings page that
/// opened it, not to the start page (issue #150): the caregiver area is not locked while such a system screen is pending.
/// </summary>
public sealed class Issue150PermissionReturnTests
{
    private static readonly string Root = FindRoot();

    [Fact]
    public void Guard_IsPendingOnlyBetweenBeginAndEnd()
    {
        var guard = new ExternalSystemUiGuard();

        Assert.False(guard.IsPending);
        guard.Begin();
        guard.Begin();
        Assert.True(guard.IsPending);
        guard.End();
        Assert.False(guard.IsPending);
    }

    [Fact]
    public void BackgroundLock_IsSkippedWhileASystemScreenOpenedByTheAppIsPending()
    {
        var source = Read("AppAccessCoordinator.cs");
        var stopped = Between(source, "private void OnWindowStopped(", "private void OnWindowActivated(");

        Assert.Contains("externalUi?.IsPending == true", stopped, StringComparison.Ordinal);
        Assert.True(
            stopped.IndexOf("return;", StringComparison.Ordinal)
            < stopped.IndexOf("_adminSession.Lock(AdminLockReason.AppBackgrounded)", StringComparison.Ordinal),
            "The pending system screen must be checked before the caregiver area is locked.");
    }

    [Fact]
    public void PendingSystemScreen_IsClearedWhenTheAppIsInTheForegroundAgain()
    {
        var source = Read("AppAccessCoordinator.cs");

        Assert.Contains("_window.Activated += OnWindowActivated;", source, StringComparison.Ordinal);
        Assert.Contains("_window.Activated -= OnWindowActivated;", source, StringComparison.Ordinal);
        Assert.Contains(
            "GetService<IExternalSystemUiGuard>()?.End();",
            Between(source, "private void OnWindowActivated(", "private async void OnWindowResumed("),
            StringComparison.Ordinal);
    }

    [Fact]
    public void PermissionsOverview_MarksEveryGrantActionAndTheAppInfoPage()
    {
        var source = Read("Services", "PermissionOverview", "PermissionsOverviewService.cs");

        Assert.Contains("_externalUi?.Begin();", Between(source, "public async Task RequestAsync(AppPermissionId id)", "public Task<bool> OpenAppSettingsAsync()"), StringComparison.Ordinal);
        Assert.Contains("_externalUi?.Begin();", Between(source, "public Task<bool> OpenAppSettingsAsync()", "private async Task<bool> OpenAppSettingsCoreAsync()"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Platforms/Android/Services/PermissionOverview/AndroidPermissionPlatform.cs", 2)]
    [InlineData("Platforms/Android/Services/Emergency/AndroidEmergencySmsSender.cs", 1)]
    [InlineData("Platforms/Android/Services/AndroidCallDetectionAccess.cs", 3)]
    [InlineData("Platforms/Android/Services/Places/AndroidLocationPermissionService.cs", 2)]
    [InlineData("Platforms/Android/Services/AndroidCallLogSource.cs", 1)]
    [InlineData("Platforms/Android/Services/Contacts/AndroidContactPermissionService.cs", 2)]
    [InlineData("Platforms/Android/Services/AndroidDeviceCalendarSource.cs", 1)]
    [InlineData("Platforms/Android/Services/Clock/AndroidAlarmPermissionService.cs", 1)]
    [InlineData("Platforms/Android/Services/Power/AndroidBatteryOptimizationService.cs", 1)]
    [InlineData("Platforms/Android/Services/Apps/AndroidActiveNotificationSource.cs", 1)]
    [InlineData("Platforms/Android/Services/Phone/AndroidDefaultDialerService.cs", 2)]
    [InlineData("Platforms/Android/Services/AndroidKioskPlatform.cs", 1)]
    [InlineData("Services/Settings/Maui/MauiAppSettingsLauncher.cs", 1)]
    public void EverySystemScreenOpenedByTheApp_IsMarked(string path, int expected)
    {
        var source = File.ReadAllText(Path.Combine(Root, path));
        var marker = path.EndsWith("MauiAppSettingsLauncher.cs", StringComparison.Ordinal)
            ? "_externalUi.Begin();"
            : "ExternalSystemUi.Begin();";

        Assert.Equal(expected, source.Split(marker).Length - 1);
    }

    [Fact]
    public void Guard_IsRegistered()
    {
        Assert.Contains("IExternalSystemUiGuard, Erinnerfant.Services.Security.ExternalSystemUiGuard", Read("MauiProgram.cs"), StringComparison.Ordinal);
    }

    private static string Between(string source, string start, string end)
    {
        var from = source.IndexOf(start, StringComparison.Ordinal);
        Assert.True(from >= 0, $"'{start}' not found");
        var to = source.IndexOf(end, from + start.Length, StringComparison.Ordinal);
        Assert.True(to > from, $"'{end}' not found after '{start}'");
        return source[from..to];
    }

    private static string Read(params string[] parts) => File.ReadAllText(Path.Combine([Root, .. parts]));

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Erinnerfant.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
