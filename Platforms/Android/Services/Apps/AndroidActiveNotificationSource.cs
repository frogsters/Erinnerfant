using Android.App;
using Android.Content;
using Erinnerfant.Services.Apps;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;
using AndroidSettings = Android.Provider.Settings;

namespace Erinnerfant.Platforms.Android.Services.Apps;

/// <summary>
/// <see cref="IActiveNotificationSource"/> on Android (issues #65, #116): holds what <see cref="ErinnerfantNotificationListener"/>
/// last reported. The system binds the listener only after the admin granted the notification access; on Android 13+ a
/// sideloaded APK first needs "Eingeschränkte Einstellungen zulassen" in the app info.
/// </summary>
public sealed class AndroidActiveNotificationSource : IActiveNotificationSource
{
    private readonly ILogger<AndroidActiveNotificationSource> _logger;
    private readonly object _gate = new();
    private IReadOnlyList<ActiveNotification> _notifications = [];
    private bool _isConnected;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidActiveNotificationSource"/> class.
    /// </summary>
    public AndroidActiveNotificationSource(ILogger<AndroidActiveNotificationSource> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public bool IsSupported => true;

    /// <inheritdoc />
    public bool HasAccess
    {
        get
        {
            try
            {
                var manager = AndroidApplication.Context.GetSystemService(Context.NotificationService) as NotificationManager;
                return manager?.IsNotificationListenerAccessGranted(ListenerComponent) == true;
            }
            catch (Java.Lang.Exception ex)
            {
                _logger.LogWarning(ex, "Reading the notification access failed");
                return false;
            }
        }
    }

    /// <inheritdoc />
    public bool IsConnected
    {
        get
        {
            lock (_gate)
            {
                return _isConnected;
            }
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<ActiveNotification> Notifications
    {
        get
        {
            lock (_gate)
            {
                return _notifications;
            }
        }
    }

    private static ComponentName ListenerComponent =>
        new(AndroidApplication.Context, Java.Lang.Class.FromType(typeof(ErinnerfantNotificationListener)));

    /// <inheritdoc />
    public void OpenAccessSettings()
    {
        try
        {
            // Android 11+ opens the switch of Erinnerfant directly; the list of all listeners is the fallback.
            var intent = new Intent(AndroidSettings.ActionNotificationListenerDetailSettings)
                .PutExtra(AndroidSettings.ExtraNotificationListenerComponentName, ListenerComponent.FlattenToString())
                .AddFlags(ActivityFlags.NewTask);
            if (intent.ResolveActivity(AndroidApplication.Context.PackageManager!) is null)
            {
                intent = new Intent(AndroidSettings.ActionNotificationListenerSettings).AddFlags(ActivityFlags.NewTask);
            }

            ExternalSystemUi.Begin();
            AndroidApplication.Context.StartActivity(intent);
        }
        catch (Exception ex) when (ex is Java.Lang.Exception or InvalidOperationException)
        {
            _logger.LogError(ex, "Opening the notification access settings failed");
        }
    }

    /// <summary>Takes the notifications the connected listener reads now.</summary>
    internal void Publish(IReadOnlyList<ActiveNotification> notifications)
    {
        lock (_gate)
        {
            _notifications = notifications;
            _isConnected = true;
        }

        RaiseChanged();
    }

    /// <summary>Forgets the notifications after the listener was disconnected, e.g. because the access was revoked.</summary>
    internal void Disconnect()
    {
        lock (_gate)
        {
            _notifications = [];
            _isConnected = false;
        }

        _logger.LogInformation("Notification listener disconnected");
        RaiseChanged();
    }

    private void RaiseChanged()
    {
        try
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Handling changed notifications failed");
        }
    }
}
