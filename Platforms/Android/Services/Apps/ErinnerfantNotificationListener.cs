using Android.App;
using Android.Content;
using Android.Service.Notification;
using Erinnerfant.Services.Apps;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Platforms.Android.Services.Apps;

/// <summary>
/// Android's <see cref="NotificationListenerService"/> of Erinnerfant (issues #65, #116): reads which apps show notifications,
/// with their category and number, for the badges on the app tiles and the missed-call hint of the start page. Title and text
/// are never read. The system binds it only while the notification access is granted.
/// </summary>
[Service(
    Name = "at.erinnerfant.app.NotificationListener",
    Exported = true,
    Permission = "android.permission.BIND_NOTIFICATION_LISTENER_SERVICE")]
[IntentFilter(new[] { "android.service.notification.NotificationListenerService" })]
public sealed class ErinnerfantNotificationListener : NotificationListenerService
{
    private static AndroidActiveNotificationSource? Source =>
        IPlatformApplication.Current?.Services.GetService<IActiveNotificationSource>() as AndroidActiveNotificationSource;

    private static ILogger? Logger =>
        IPlatformApplication.Current?.Services.GetService<ILogger<ErinnerfantNotificationListener>>();

    /// <inheritdoc />
    public override void OnListenerConnected()
    {
        base.OnListenerConnected();
        Logger?.LogInformation("Notification listener connected");
        PublishActive();
    }

    /// <inheritdoc />
    public override void OnListenerDisconnected()
    {
        Source?.Disconnect();
        base.OnListenerDisconnected();
    }

    /// <inheritdoc />
    public override void OnNotificationPosted(StatusBarNotification? sbn)
    {
        // Updates of music players and downloads arrive often and never change a badge.
        if (sbn?.IsOngoing == true)
        {
            return;
        }

        PublishActive();
    }

    /// <inheritdoc />
    public override void OnNotificationRemoved(StatusBarNotification? sbn) => PublishActive();

    /// <summary>Maps a status bar notification without reading its title or text; <c>null</c> if it is incomplete.</summary>
    internal static ActiveNotification? ToActive(StatusBarNotification sbn)
    {
        var notification = sbn.Notification;
        if (notification is null || string.IsNullOrEmpty(sbn.PackageName) || string.IsNullOrEmpty(sbn.Key))
        {
            return null;
        }

        return new ActiveNotification(
            sbn.Key,
            sbn.PackageName,
            DateTimeOffset.FromUnixTimeMilliseconds(sbn.PostTime).UtcDateTime,
            notification.Category,
            notification.Number,
            sbn.IsOngoing,
            (notification.Flags & NotificationFlags.GroupSummary) != 0);
    }

    private void PublishActive()
    {
        if (Source is not { } source)
        {
            return;
        }

        try
        {
            var notifications = (GetActiveNotifications() ?? [])
                .Select(ToActive)
                .OfType<ActiveNotification>()
                .Where(n => !string.Equals(n.PackageName, PackageName, StringComparison.Ordinal))
                .ToList();
            source.Publish(notifications);
        }
        catch (Exception ex) when (ex is Java.Lang.Exception or InvalidOperationException)
        {
            // Thrown while the listener is not or no longer connected; the next callback reads again.
            Logger?.LogWarning(ex, "Reading the active notifications failed");
        }
    }
}
