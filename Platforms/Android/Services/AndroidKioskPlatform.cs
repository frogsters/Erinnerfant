using Android.App;
using Android.Content;
using Android.Content.PM;
using Erinnerfant.Services.Kiosk;
using AndroidApplication = Android.App.Application;
using AndroidSettings = Android.Provider.Settings;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// <see cref="IKioskPlatform"/> on Android screen pinning (<c>startLockTask</c>) and the disabled-by-default
/// <c>KioskLauncherAlias</c> of <c>AndroidManifest.xml</c>, which offers the app as home app only while enabled.
/// </summary>
public sealed class AndroidKioskPlatform : IKioskPlatform
{
    /// <summary>Class name of the home launcher alias, relative to the package, as declared in the manifest.</summary>
    public const string LauncherAliasName = ".KioskLauncherAlias";

    /// <inheritdoc />
    public bool IsSupported => true;

    /// <inheritdoc />
    public KioskLockState LockState =>
        (Context.GetSystemService(Context.ActivityService) as ActivityManager)?.LockTaskModeState switch
        {
            LockTaskMode.Pinned => KioskLockState.Pinned,
            LockTaskMode.Locked => KioskLockState.Locked,
            _ => KioskLockState.Inactive
        };

    /// <inheritdoc />
    public bool IsHomeLauncherEnabled =>
        PackageManager.GetComponentEnabledSetting(LauncherAlias) == ComponentEnabledState.Enabled;

    /// <inheritdoc />
    public bool IsDefaultHomeApp
    {
        get
        {
            var home = new Intent(Intent.ActionMain).AddCategory(Intent.CategoryHome);
            var resolved = OperatingSystem.IsAndroidVersionAtLeast(33)
                ? PackageManager.ResolveActivity(home, PackageManager.ResolveInfoFlags.Of((long)PackageInfoFlags.MatchDefaultOnly))
                : PackageManager.ResolveActivity(home, PackageInfoFlags.MatchDefaultOnly);
            return resolved?.ActivityInfo?.PackageName == Context.PackageName;
        }
    }

    private static Context Context => AndroidApplication.Context;

    private static PackageManager PackageManager =>
        Context.PackageManager ?? throw new InvalidOperationException("The package manager is not available.");

    private static ComponentName LauncherAlias => new(Context.PackageName!, Context.PackageName + LauncherAliasName);

    private static Activity CurrentActivity =>
        Platform.CurrentActivity ?? throw new InvalidOperationException("No activity is shown.");

    /// <inheritdoc />
    public void StartLockTask() => CurrentActivity.StartLockTask();

    /// <inheritdoc />
    public void StopLockTask() => CurrentActivity.StopLockTask();

    /// <inheritdoc />
    public void SetHomeLauncherEnabled(bool enabled) =>
        PackageManager.SetComponentEnabledSetting(
            LauncherAlias,
            enabled ? ComponentEnabledState.Enabled : ComponentEnabledState.Disabled,
            ComponentEnableOption.DontKillApp);

    /// <inheritdoc />
    public void OpenHomeSettings()
    {
        var intent = new Intent(AndroidSettings.ActionHomeSettings);
        if (intent.ResolveActivity(PackageManager) is null)
        {
            intent = new Intent(AndroidSettings.ActionSettings);
        }

        intent.AddFlags(ActivityFlags.NewTask);
        ExternalSystemUi.Begin();
        CurrentActivity.StartActivity(intent);
    }
}
