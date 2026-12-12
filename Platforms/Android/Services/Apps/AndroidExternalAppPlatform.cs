using Android.App.Admin;
using Android.Content;
using Android.Content.PM;
using Erinnerfant.Services.Apps;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Apps;

/// <summary>
/// <see cref="IExternalAppPlatform"/> on <c>PackageManager.getLaunchIntentForPackage</c>: the launcher activity of
/// another app is started in its own task, so the home button or back leads to Erinnerfant again.
/// </summary>
public sealed class AndroidExternalAppPlatform : IExternalAppPlatform
{
    private static Context Context => AndroidApplication.Context;

    private static PackageManager PackageManager =>
        Context.PackageManager ?? throw new InvalidOperationException("The package manager is not available.");

    /// <inheritdoc />
    public bool IsInstalled(string packageName) => PackageManager.GetLaunchIntentForPackage(packageName) is not null;

    /// <inheritdoc />
    public bool IsPermittedInLockTask(string packageName) =>
        (Context.GetSystemService(Context.DevicePolicyService) as DevicePolicyManager)?.IsLockTaskPermitted(packageName) == true;

    /// <inheritdoc />
    public bool TryLaunch(string packageName)
    {
        var intent = PackageManager.GetLaunchIntentForPackage(packageName);
        if (intent is null)
        {
            return false;
        }

        intent.AddFlags(ActivityFlags.NewTask | ActivityFlags.ResetTaskIfNeeded);
        ((Context?)Platform.CurrentActivity ?? Context).StartActivity(intent);
        return true;
    }
}
