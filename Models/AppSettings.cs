namespace Erinnerfant.Models;

/// <summary>Color theme choice.</summary>
public enum ThemeMode
{
    /// <summary>Follow the device setting.</summary>
    System,

    /// <summary>Always light.</summary>
    Light,

    /// <summary>Always dark.</summary>
    Dark
}

/// <summary>Contrast level of the color palette.</summary>
/// <remarks>Values are fixed explicitly: new options are appended, so stored settings never change meaning.</remarks>
public enum ContrastMode
{
    /// <summary>Calm palette meeting WCAG AA.</summary>
    Normal = 0,

    /// <summary>Maximum-contrast palette meeting WCAG AAA.</summary>
    High = 1,

    /// <summary>High contrast while the device asks for more contrast (Android accessibility settings), otherwise normal.</summary>
    System = 2
}

/// <summary>Text size choice.</summary>
/// <remarks>
/// Values are fixed explicitly: new options are appended, so stored settings never change meaning.
/// </remarks>
public enum TextScale
{
    /// <summary>Default sizes.</summary>
    Normal = 0,

    /// <summary>Larger text.</summary>
    Large = 1,

    /// <summary>Largest text.</summary>
    ExtraLarge = 2,

    /// <summary>Smaller text that fits more content on the screen.</summary>
    Small = 3,

    /// <summary>Smallest text; also the fixed size of all settings pages.</summary>
    ExtraSmall = 4
}

/// <summary>How the red help button (SOS) is shown on the start page (issues #29, #60).</summary>
/// <remarks>Values are fixed explicitly: new options are appended, so stored settings never change meaning.</remarks>
public enum HelpButtonStyle
{
    /// <summary>Full-width red strip directly beneath the header (default).</summary>
    Prominent = 0,

    /// <summary>Red "SOS" button in the title bar next to the app name; no strip beneath the header.</summary>
    Compact = 1,

    /// <summary>No help button anywhere on the start page.</summary>
    Hidden = 2
}

/// <summary>How the secondary actions of the start page tiles (contacts, places, lists, hint cards) are opened (issue #76).</summary>
/// <remarks>
/// A separate axis from the purely visual <see cref="AppSettings.SimpleView"/> and from the text size. Values are fixed
/// explicitly: new options are appended, so stored settings never change meaning.
/// </remarks>
public enum InteractionMode
{
    /// <summary>Only a long press opens the actions; the three-dot button is hidden ("Normal").</summary>
    LongPressOnly = 0,

    /// <summary>A long press and the three-dot button both open the actions ("Beides", the default).</summary>
    Both = 1,

    /// <summary>Only the three-dot button opens the actions; a long press counts as a normal tap ("Einfach").</summary>
    ButtonOnly = 2
}

/// <summary>Whether the user may add new places on the places overview (issue #77).</summary>
/// <remarks>Values are fixed explicitly: new options are appended, so stored settings never change meaning.</remarks>
public enum PlaceAddPermission
{
    /// <summary>Allowed in the normal view, hidden in the simple view.</summary>
    Automatic = 0,

    /// <summary>Allowed in both views.</summary>
    Allowed = 1,

    /// <summary>Never offered.</summary>
    Blocked = 2
}

/// <summary>Landscape the elephant of the start page header stands in (issue #31); it follows the elephant's mood (issue #79).</summary>
/// <remarks>Values are fixed explicitly: new options are appended.</remarks>
public enum TamagotchiScene
{
    /// <summary>Green meadow ("Wiese").</summary>
    Meadow = 0,

    /// <summary>Warm desert ("Wüste").</summary>
    Desert = 1
}

/// <summary>How buttons across the app combine icons and labels (issues #133, #134).</summary>
/// <remarks>Values are fixed explicitly: new options are appended, so stored settings never change meaning.</remarks>
public enum ButtonPresentation
{
    /// <summary>Icon with a small label below (default, both seeing and phone experience independent).</summary>
    IconWithLabel = 0,

    /// <summary>Larger icon with a label below or beside it (when seeing or phone experience needs support).</summary>
    LargeIconWithLabel = 1,

    /// <summary>Text only, large (when seeing needs strong support).</summary>
    TextOnly = 2
}

/// <summary>How the reminder to note a finished phone call reaches the user (issue #33).</summary>
/// <remarks>Values are fixed explicitly: new options are appended, so stored settings never change meaning.</remarks>
public enum CallNoteReminderChannel
{
    /// <summary>Android system notification and hint card on the start page.</summary>
    Both = 0,

    /// <summary>Only the classic Android system notification.</summary>
    AndroidNotificationOnly = 1,

    /// <summary>Only the hint card on the start page.</summary>
    DashboardCardOnly = 2
}

/// <summary>
/// User-selectable appearance settings.
/// </summary>
/// <param name="Theme">Light, dark or system theme.</param>
/// <param name="Contrast">Normal, high or device-controlled contrast. An explicit choice always wins over the device.</param>
/// <param name="TextScale">Text size.</param>
/// <param name="UseDynamicColors">
/// Whether normal-contrast palettes follow the Material You wallpaper colors where the device supports them.
/// High contrast always keeps its fixed palettes.
/// </param>
/// <param name="MuteCardTones">
/// Whether the deep alert tone of newly arriving proactive cards is silenced while the app is open (issue #24).
/// System notifications in the background are not affected.
/// </param>
/// <param name="MinimumCallSeconds">
/// Minimum duration of a call, in seconds, for a contact to count as contacted (issue #22); the admin can lower it from
/// 60 down to 30 seconds, see <see cref="EvaluationLimits"/>.
/// </param>
/// <param name="MinimumTripMinutes">Minimum duration of a vehicle trip, in minutes, for it to count in scoring (issues #22, #26).</param>
/// <param name="MinimumTripMeters">Minimum distance of a vehicle trip, in meters, for it to count in scoring (issues #22, #26).</param>
/// <param name="SimpleView">
/// Whether the start page leaves out decorative pictures and the ambient background (issue #29); high contrast always does.
/// </param>
/// <param name="HelpButtonStyle">How the red help button is shown on the start page (issue #29).</param>
/// <param name="StartInKioskMode">
/// Whether the app pins its screen (Android screen pinning) on every start, so it is not left by accident (issue #30).
/// </param>
/// <param name="EnableHomeLauncher">
/// Whether Erinnerfant is offered to Android as a home app (launcher) for a dedicated device (issue #30).
/// </param>
/// <param name="ShowTamagotchi">
/// Whether the elephant lives in the start page header and reacts to everyday activity (issue #31); only in the normal
/// view, never in the simple view or with high contrast.
/// </param>
/// <param name="TamagotchiAllowGrumpyMood">
/// Whether the elephant may become grumpy when neglected; off, its lowest mood is sad (issue #31).
/// </param>
/// <param name="PlaceAddPermission">Whether the user may add new places on the places overview (issue #77).</param>
/// <param name="InteractionMode">
/// How the actions menus of the start page tiles are opened: long press, three-dot button or both (issue #76). Independent
/// of <paramref name="SimpleView"/> and <paramref name="TextScale"/>.
/// </param>
/// <param name="ShowOtherContacts">
/// Whether the contacts page lists the other contacts of the device address book below the groups; off by default (issue #119).
/// </param>
/// <param name="AllowContactEditing">
/// Whether the user may add, change and delete contacts on the contacts page without the admin PIN; off by default (issue #119).
/// </param>
/// <param name="CallNoteReminderChannel">How the reminder to note a finished phone call is delivered (issue #33).</param>
/// <param name="DemoMode">
/// Whether the demo mode accelerates the elephant, its visitors and the start page hints to minutes and seconds, only
/// for testing and presentations (issue #33).
/// </param>
/// <param name="PhotoPoolSize">
/// How many of the newest own photos the central photo pool includes, see <see cref="Photos.PhotoPoolSize"/> (issue #34).
/// </param>
/// <param name="DailyCheckIns">Whether gentle check-ins are spread over the day (issue #37).</param>
/// <param name="CheckInsPerDay">
/// How many check-ins are shown per day, from <see cref="MinCheckInsPerDay"/> to <see cref="MaxCheckInsPerDay"/>; the
/// number of the check-ins of <paramref name="DailyCheckIns"/> (issue #53).
/// </param>
/// <param name="AppOpenGreeting">How the start page greets after a longer pause (issue #37).</param>
/// <param name="GentleHaptics">Whether gentle impulses come with a short, soft vibration (issue #37).</param>
/// <param name="QuietHours">The quiet hours of all hints, check-ins and greetings (issue #37).</param>
/// <param name="MorningRoutine">Whether a calm morning invitation offers the diary review with a recall quiz (issue #49).</param>
/// <param name="AutoReadGameInstructions">
/// Whether the games read their short briefing aloud by themselves at every level start; off by default, the
/// "Vorlesen" button of every game stays available either way (issue #125).
/// </param>
/// <param name="MorningRoutineMinutes">
/// The local time of the morning invitation in minutes after midnight, by default 08:30 (issue #49).
/// </param>
public sealed record AppSettings(
    ThemeMode Theme = ThemeMode.System,
    ContrastMode Contrast = ContrastMode.System,
    TextScale TextScale = TextScale.Normal,
    bool UseDynamicColors = true,
    bool MuteCardTones = false,
    int MinimumCallSeconds = EvaluationLimits.DefaultMinimumCallSeconds,
    int MinimumTripMinutes = EvaluationLimits.DefaultMinimumTripMinutes,
    int MinimumTripMeters = EvaluationLimits.DefaultMinimumTripMeters,
    bool SimpleView = false,
    HelpButtonStyle HelpButtonStyle = HelpButtonStyle.Prominent,
    bool StartInKioskMode = false,
    bool EnableHomeLauncher = false,
    bool ShowTamagotchi = true,
    bool TamagotchiAllowGrumpyMood = true,
    CallNoteReminderChannel CallNoteReminderChannel = CallNoteReminderChannel.Both,
    bool DemoMode = false,
    int PhotoPoolSize = Photos.PhotoPoolSize.Default,
    bool DailyCheckIns = true,
    AppOpenGreeting AppOpenGreeting = AppOpenGreeting.Chime,
    bool GentleHaptics = true,
    QuietHoursPreset QuietHours = QuietHoursPreset.Standard,
    bool MorningRoutine = true,
    int MorningRoutineMinutes = AppSettings.DefaultMorningRoutineMinutes,
    int CheckInsPerDay = AppSettings.DefaultCheckInsPerDay,
    PlaceAddPermission PlaceAddPermission = PlaceAddPermission.Automatic,
    InteractionMode InteractionMode = InteractionMode.Both,
    bool ShowOtherContacts = false,
    bool AllowContactEditing = false,
    bool AutoReadGameInstructions = false,
    ButtonPresentation ButtonPresentation = ButtonPresentation.IconWithLabel,
    int ShortCallSeconds = CallRules.ShortCallThresholdSeconds,
    bool CallbackForUnknownNumbers = false)
{
    /// <summary>The fewest check-ins per day.</summary>
    public const int MinCheckInsPerDay = 1;

    /// <summary>The most check-ins per day; one for each of the five daily windows.</summary>
    public const int MaxCheckInsPerDay = 5;

    /// <summary>The default number of check-ins per day (issue #53); up from the three of issue #37.</summary>
    public const int DefaultCheckInsPerDay = 4;

    /// <summary>The default time of the morning invitation: 08:30.</summary>
    public const int DefaultMorningRoutineMinutes = (8 * 60) + 30;

    /// <summary>Gets a value indicating whether <paramref name="count"/> is an allowed number of check-ins per day.</summary>
    public static bool IsValidCheckInsPerDay(int count) => count is >= MinCheckInsPerDay and <= MaxCheckInsPerDay;

    /// <summary>Gets a value indicating whether <paramref name="minutes"/> is a valid time of day in minutes after midnight.</summary>
    public static bool IsValidMorningRoutineMinutes(int minutes) => minutes is >= 0 and < 24 * 60;

    /// <summary>Gets the time of the morning invitation.</summary>
    public TimeOnly MorningRoutineTime => TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(MorningRoutineMinutes));
}
