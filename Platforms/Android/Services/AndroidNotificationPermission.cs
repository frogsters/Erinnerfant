using Android;
using Android.Content;
using Android.Content.PM;
using AndroidX.Core.App;
using AndroidX.Core.Content;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>Shared check whether the app may post notifications.</summary>
internal static class AndroidNotificationPermission
{
    /// <summary>Gets whether notifications are allowed: the runtime permission on Android 13+ and the app's switch.</summary>
    public static bool CanNotify(Context context) =>
        (!OperatingSystem.IsAndroidVersionAtLeast(33)
            || ContextCompat.CheckSelfPermission(context, Manifest.Permission.PostNotifications) == Permission.Granted)
        && NotificationManagerCompat.From(context)?.AreNotificationsEnabled() == true;
}
