namespace Erinnerfant.Models.PermissionOverview;

/// <summary>
/// The central catalog of every Android permission and system role Erinnerfant uses (issue #124). The manifest guard test
/// checks that every <c>uses-permission</c> of <c>AndroidManifest.xml</c> is either mapped to an entry here or listed in
/// <see cref="InstallTimePermissions"/>, so a new permission cannot slip past the overview unnoticed.
/// </summary>
public static class PermissionCatalog
{
    /// <summary>Prefix of Android framework permission names.</summary>
    public const string AndroidPermissionPrefix = "android.permission.";

    /// <summary>
    /// Non-interactive normal permissions granted at install time, which the user never has to allow and which therefore
    /// do not appear in the overview: network access, vibration, keeping the device awake, restarting alarms after a
    /// reboot, foreground services and biometric unlock.
    /// </summary>
    public static IReadOnlySet<string> InstallTimePermissions { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "INTERNET",
        "ACCESS_NETWORK_STATE",
        "VIBRATE",
        "WAKE_LOCK",
        "RECEIVE_BOOT_COMPLETED",
        "FOREGROUND_SERVICE",
        "FOREGROUND_SERVICE_LOCATION",
        "USE_BIOMETRIC",
    };

    /// <summary>Gets all entries in display order.</summary>
    public static IReadOnlyList<AppPermissionDefinition> Entries { get; } =
    [
        new(AppPermissionId.Notifications, AppPermissionCategory.Runtime, ["POST_NOTIFICATIONS"],
            "PermissionNotificationsTitle", "PermissionNotificationsDescription"),
        new(AppPermissionId.ContactsRead, AppPermissionCategory.Runtime, ["READ_CONTACTS"],
            "PermissionContactsReadTitle", "PermissionContactsReadDescription"),
        new(AppPermissionId.ContactsWrite, AppPermissionCategory.Runtime, ["WRITE_CONTACTS"],
            "PermissionContactsWriteTitle", "PermissionContactsWriteDescription"),
        new(AppPermissionId.CallPhone, AppPermissionCategory.Runtime, ["CALL_PHONE"],
            "PermissionCallPhoneTitle", "PermissionCallPhoneDescription"),
        new(AppPermissionId.PhoneState, AppPermissionCategory.Runtime, ["READ_PHONE_STATE"],
            "PermissionPhoneStateTitle", "PermissionPhoneStateDescription"),
        new(AppPermissionId.CallLog, AppPermissionCategory.Runtime, ["READ_CALL_LOG"],
            "PermissionCallLogTitle", "PermissionCallLogDescription", IsOptional: true),
        new(AppPermissionId.SendSms, AppPermissionCategory.Runtime, ["SEND_SMS"],
            "PermissionSendSmsTitle", "PermissionSendSmsDescription"),
        new(AppPermissionId.Calendar, AppPermissionCategory.Runtime, ["READ_CALENDAR"],
            "PermissionCalendarTitle", "PermissionCalendarDescription"),
        new(AppPermissionId.LocationForeground, AppPermissionCategory.Runtime, ["ACCESS_COARSE_LOCATION", "ACCESS_FINE_LOCATION"],
            "PermissionLocationTitle", "PermissionLocationDescription"),
        new(AppPermissionId.LocationBackground, AppPermissionCategory.Runtime, ["ACCESS_BACKGROUND_LOCATION"],
            "PermissionBackgroundLocationTitle", "PermissionBackgroundLocationDescription"),
        new(AppPermissionId.Microphone, AppPermissionCategory.Runtime, ["RECORD_AUDIO"],
            "PermissionMicrophoneTitle", "PermissionMicrophoneDescription"),
        new(AppPermissionId.Bluetooth, AppPermissionCategory.Runtime, ["BLUETOOTH_CONNECT", "BLUETOOTH"],
            "PermissionBluetoothTitle", "PermissionBluetoothDescription"),

        new(AppPermissionId.ExactAlarm, AppPermissionCategory.SpecialAccess, ["SCHEDULE_EXACT_ALARM"],
            "PermissionExactAlarmTitle", "PermissionExactAlarmDescription"),
        new(AppPermissionId.FullScreenIntent, AppPermissionCategory.SpecialAccess, ["USE_FULL_SCREEN_INTENT"],
            "PermissionFullScreenTitle", "PermissionFullScreenDescription"),
        new(AppPermissionId.BatteryOptimization, AppPermissionCategory.SpecialAccess, [],
            "PermissionBatteryTitle", "PermissionBatteryDescription"),
        new(AppPermissionId.NotificationListener, AppPermissionCategory.SpecialAccess, [],
            "PermissionNotificationAccessTitle", "PermissionNotificationAccessDescription", IsOptional: true),
        new(AppPermissionId.DefaultDialer, AppPermissionCategory.SpecialAccess, [],
            "PermissionDefaultDialerTitle", "PermissionDefaultDialerDescription", IsOptional: true),
        new(AppPermissionId.CallScreening, AppPermissionCategory.SpecialAccess, [],
            "PermissionCallScreeningTitle", "PermissionCallScreeningDescription", IsOptional: true),
        new(AppPermissionId.HomeLauncher, AppPermissionCategory.SpecialAccess, [],
            "PermissionHomeLauncherTitle", "PermissionHomeLauncherDescription", IsOptional: true),
    ];

    /// <summary>Gets every manifest permission name accounted for by a catalog entry.</summary>
    public static IReadOnlySet<string> CatalogedManifestPermissions { get; } =
        Entries.SelectMany(e => e.ManifestPermissions).ToHashSet(StringComparer.Ordinal);

    /// <summary>Finds the entry with <paramref name="id"/>.</summary>
    public static AppPermissionDefinition Get(AppPermissionId id) => Entries.First(e => e.Id == id);

    /// <summary>
    /// Gets whether the manifest permission <paramref name="androidName"/> (full name or without prefix) is accounted for,
    /// either by a catalog entry or by the install-time allowlist.
    /// </summary>
    public static bool IsAccountedFor(string androidName)
    {
        ArgumentNullException.ThrowIfNull(androidName);
        var name = androidName.StartsWith(AndroidPermissionPrefix, StringComparison.Ordinal)
            ? androidName[AndroidPermissionPrefix.Length..]
            : androidName;

        // Permissions of the app itself (e.g. the AndroidX dynamic receiver permission) are not user permissions.
        if (!androidName.StartsWith(AndroidPermissionPrefix, StringComparison.Ordinal) && androidName.Contains('.', StringComparison.Ordinal))
        {
            return true;
        }

        return CatalogedManifestPermissions.Contains(name) || InstallTimePermissions.Contains(name);
    }
}
