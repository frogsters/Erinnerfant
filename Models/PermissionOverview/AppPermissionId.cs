namespace Erinnerfant.Models.PermissionOverview;

/// <summary>
/// Identifiers of the Android permissions and system roles shown in the central permissions overview (issue #124).
/// </summary>
public enum AppPermissionId
{
    /// <summary>Posting notifications (<c>POST_NOTIFICATIONS</c>).</summary>
    Notifications,

    /// <summary>Reading the address book (<c>READ_CONTACTS</c>).</summary>
    ContactsRead,

    /// <summary>Adding, changing and deleting contacts (<c>WRITE_CONTACTS</c>).</summary>
    ContactsWrite,

    /// <summary>Placing calls directly (<c>CALL_PHONE</c>).</summary>
    CallPhone,

    /// <summary>Detecting calls for the diary (<c>READ_PHONE_STATE</c>).</summary>
    PhoneState,

    /// <summary>Reading the device call log while holding <c>ROLE_DIALER</c> (<c>READ_CALL_LOG</c>, issue #132).</summary>
    CallLog,

    /// <summary>Sending the emergency SMS (<c>SEND_SMS</c>).</summary>
    SendSms,

    /// <summary>Reading device calendar appointments (<c>READ_CALENDAR</c>).</summary>
    Calendar,

    /// <summary>Location while the app is in use (<c>ACCESS_COARSE_LOCATION</c>, <c>ACCESS_FINE_LOCATION</c>).</summary>
    LocationForeground,

    /// <summary>Location in the background (<c>ACCESS_BACKGROUND_LOCATION</c>).</summary>
    LocationBackground,

    /// <summary>Microphone for speech input (<c>RECORD_AUDIO</c>).</summary>
    Microphone,

    /// <summary>Paired Bluetooth devices for vehicle detection (<c>BLUETOOTH_CONNECT</c>, <c>BLUETOOTH</c>).</summary>
    Bluetooth,

    /// <summary>Exact alarms and reminders (<c>SCHEDULE_EXACT_ALARM</c>).</summary>
    ExactAlarm,

    /// <summary>Full-screen alarm over the lock screen (<c>USE_FULL_SCREEN_INTENT</c>).</summary>
    FullScreenIntent,

    /// <summary>Exemption from battery optimization.</summary>
    BatteryOptimization,

    /// <summary>Notification access of the notification listener.</summary>
    NotificationListener,

    /// <summary>Default phone app role.</summary>
    DefaultDialer,

    /// <summary>Call screening role for detecting calls outside Erinnerfant.</summary>
    CallScreening,

    /// <summary>Erinnerfant as the default home app of the kiosk mode.</summary>
    HomeLauncher,
}
