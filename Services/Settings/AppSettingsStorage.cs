using Erinnerfant.Models;
using Erinnerfant.Models.Photos;
using Erinnerfant.Services.Dashboard;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// Maps <see cref="AppSettings"/> to and from stored key/value pairs. Missing or invalid values fall back
/// to the defaults, so settings written by older app versions keep working.
/// </summary>
public static class AppSettingsStorage
{
    /// <summary>Key of <see cref="AppSettings.Theme"/>.</summary>
    public const string ThemeKey = "settings.theme";

    /// <summary>Key of <see cref="AppSettings.Contrast"/>.</summary>
    public const string ContrastKey = "settings.contrast";

    /// <summary>Key of <see cref="AppSettings.TextScale"/>.</summary>
    public const string TextScaleKey = "settings.textScale";

    /// <summary>Key of <see cref="AppSettings.UseDynamicColors"/> (added in 1.5).</summary>
    public const string DynamicColorsKey = "settings.dynamicColors";

    /// <summary>Key of <see cref="AppSettings.MuteCardTones"/> (added with the proactive cards of issue #24).</summary>
    public const string MuteCardTonesKey = "settings.muteCardTones";

    /// <summary>Key of <see cref="AppSettings.MinimumCallSeconds"/>.</summary>
    public const string MinimumCallSecondsKey = "settings.minimumCallSeconds";

    /// <summary>Key of <see cref="AppSettings.MinimumTripMinutes"/>.</summary>
    public const string MinimumTripMinutesKey = "settings.minimumTripMinutes";

    /// <summary>Key of <see cref="AppSettings.MinimumTripMeters"/>.</summary>
    public const string MinimumTripMetersKey = "settings.minimumTripMeters";

    /// <summary>Key of <see cref="AppSettings.SimpleView"/> (added with the dashboard of issue #29).</summary>
    public const string SimpleViewKey = "settings.simpleView";

    /// <summary>Key of <see cref="AppSettings.HelpButtonStyle"/> (added with the dashboard of issue #29).</summary>
    public const string HelpButtonStyleKey = "settings.helpButtonStyle";

    /// <summary>Key of <see cref="AppSettings.StartInKioskMode"/> (added with the kiosk mode of issue #30).</summary>
    public const string StartInKioskModeKey = "settings.startInKioskMode";

    /// <summary>Key of <see cref="AppSettings.EnableHomeLauncher"/> (added with the kiosk mode of issue #30).</summary>
    public const string EnableHomeLauncherKey = "settings.enableHomeLauncher";

    /// <summary>Key of <see cref="AppSettings.ShowTamagotchi"/> (added with the elephant of issue #31).</summary>
    public const string ShowTamagotchiKey = "settings.showTamagotchi";


    /// <summary>Key of <see cref="AppSettings.TamagotchiAllowGrumpyMood"/> (added with the elephant of issue #31).</summary>
    public const string TamagotchiAllowGrumpyMoodKey = "settings.tamagotchiAllowGrumpyMood";

    /// <summary>Key of <see cref="AppSettings.CallNoteReminderChannel"/> (added with the call reminder of issue #33).</summary>
    public const string CallNoteReminderChannelKey = "settings.callNoteReminderChannel";

    /// <summary>Key of <see cref="AppSettings.DemoMode"/> (added with the demo mode of issue #33).</summary>
    public const string DemoModeKey = "settings.demoMode";

    /// <summary>Key of <see cref="AppSettings.PhotoPoolSize"/> (added with the photo pool of issue #34).</summary>
    public const string PhotoPoolSizeKey = "settings.photoPoolSize";


    /// <summary>Key of <see cref="AppSettings.DailyCheckIns"/> (added with the impulses of issue #37).</summary>
    public const string DailyCheckInsKey = "settings.dailyCheckIns";

    /// <summary>Key of <see cref="AppSettings.AppOpenGreeting"/> (added with the impulses of issue #37).</summary>
    public const string AppOpenGreetingKey = "settings.appOpenGreeting";

    /// <summary>Key of <see cref="AppSettings.GentleHaptics"/> (added with the impulses of issue #37).</summary>
    public const string GentleHapticsKey = "settings.gentleHaptics";

    /// <summary>Key of <see cref="AppSettings.QuietHours"/> (added with the impulses of issue #37).</summary>
    public const string QuietHoursKey = "settings.quietHours";

    /// <summary>Key of <see cref="AppSettings.MorningRoutine"/> (added with the morning routine of issue #49).</summary>
    public const string MorningRoutineKey = "settings.morningRoutine";

    /// <summary>Key of <see cref="AppSettings.MorningRoutineMinutes"/> (added with the morning routine of issue #49).</summary>
    public const string MorningRoutineMinutesKey = "settings.morningRoutineMinutes";

    /// <summary>Key of <see cref="AppSettings.CheckInsPerDay"/> (added with the configurable check-ins of issue #53).</summary>
    public const string CheckInsPerDayKey = "settings.checkInsPerDay";

    /// <summary>Key of <see cref="AppSettings.PlaceAddPermission"/> (added with the places overview of issue #77).</summary>
    public const string PlaceAddPermissionKey = "settings.placeAddPermission";

    /// <summary>Key of <see cref="AppSettings.InteractionMode"/> (added with the interaction levels of issue #76).</summary>
    public const string InteractionModeKey = "settings.interactionMode";

    /// <summary>Key of <see cref="AppSettings.ShowOtherContacts"/> (added with the contacts page of issue #119).</summary>
    public const string ShowOtherContactsKey = "settings.showOtherContacts";

    /// <summary>Key of <see cref="AppSettings.AllowContactEditing"/> (added with the contacts page of issue #119).</summary>
    public const string AllowContactEditingKey = "settings.allowContactEditing";

    /// <summary>Key of <see cref="AppSettings.AutoReadGameInstructions"/> (added with the optional game briefing speech of issue #125).</summary>
    public const string AutoReadGameInstructionsKey = "settings.autoReadGameInstructions";

    /// <summary>Key of <see cref="AppSettings.ShortCallSeconds"/> (issue #155).</summary>
    public const string ShortCallSecondsKey = "settings.shortCallSeconds";

    /// <summary>Key of <see cref="AppSettings.CallbackForUnknownNumbers"/> (issue #155).</summary>
    public const string CallbackForUnknownNumbersKey = "settings.callbackForUnknownNumbers";

    /// <summary>Key of <see cref="AppSettings.ButtonPresentation"/> (issues #133, #134).</summary>
    public const string ButtonPresentationKey = "settings.buttonPresentation";

    private static readonly AppSettings Defaults = new();

    /// <summary>Gets the values to store for <paramref name="settings"/>.</summary>
    public static IReadOnlyDictionary<string, string> ToStoredValues(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return new Dictionary<string, string>
        {
            [ThemeKey] = SettingsValueParser.ToStoredValue(settings.Theme),
            [ContrastKey] = SettingsValueParser.ToStoredValue(settings.Contrast),
            [TextScaleKey] = SettingsValueParser.ToStoredValue(settings.TextScale),
            [DynamicColorsKey] = SettingsValueParser.ToStoredValue(settings.UseDynamicColors),
            [MuteCardTonesKey] = SettingsValueParser.ToStoredValue(settings.MuteCardTones),
            [MinimumCallSecondsKey] = SettingsValueParser.ToStoredValue(settings.MinimumCallSeconds),
            [MinimumTripMinutesKey] = SettingsValueParser.ToStoredValue(settings.MinimumTripMinutes),
            [MinimumTripMetersKey] = SettingsValueParser.ToStoredValue(settings.MinimumTripMeters),
            [SimpleViewKey] = SettingsValueParser.ToStoredValue(settings.SimpleView),
            [HelpButtonStyleKey] = SettingsValueParser.ToStoredValue(settings.HelpButtonStyle),
            [StartInKioskModeKey] = SettingsValueParser.ToStoredValue(settings.StartInKioskMode),
            [EnableHomeLauncherKey] = SettingsValueParser.ToStoredValue(settings.EnableHomeLauncher),
            [ShowTamagotchiKey] = SettingsValueParser.ToStoredValue(settings.ShowTamagotchi),
            [TamagotchiAllowGrumpyMoodKey] = SettingsValueParser.ToStoredValue(settings.TamagotchiAllowGrumpyMood),
            [CallNoteReminderChannelKey] = SettingsValueParser.ToStoredValue(settings.CallNoteReminderChannel),
            [DemoModeKey] = SettingsValueParser.ToStoredValue(settings.DemoMode),
            [PhotoPoolSizeKey] = SettingsValueParser.ToStoredValue(settings.PhotoPoolSize),
            [DailyCheckInsKey] = SettingsValueParser.ToStoredValue(settings.DailyCheckIns),
            [AppOpenGreetingKey] = SettingsValueParser.ToStoredValue(settings.AppOpenGreeting),
            [GentleHapticsKey] = SettingsValueParser.ToStoredValue(settings.GentleHaptics),
            [QuietHoursKey] = SettingsValueParser.ToStoredValue(settings.QuietHours),
            [MorningRoutineKey] = SettingsValueParser.ToStoredValue(settings.MorningRoutine),
            [MorningRoutineMinutesKey] = SettingsValueParser.ToStoredValue(settings.MorningRoutineMinutes),
            [CheckInsPerDayKey] = SettingsValueParser.ToStoredValue(settings.CheckInsPerDay),
            [PlaceAddPermissionKey] = SettingsValueParser.ToStoredValue(settings.PlaceAddPermission),
            [InteractionModeKey] = SettingsValueParser.ToStoredValue(settings.InteractionMode),
            [ShowOtherContactsKey] = SettingsValueParser.ToStoredValue(settings.ShowOtherContacts),
            [AllowContactEditingKey] = SettingsValueParser.ToStoredValue(settings.AllowContactEditing),
            [AutoReadGameInstructionsKey] = SettingsValueParser.ToStoredValue(settings.AutoReadGameInstructions),
            [ButtonPresentationKey] = SettingsValueParser.ToStoredValue(settings.ButtonPresentation),
            [ShortCallSecondsKey] = SettingsValueParser.ToStoredValue(settings.ShortCallSeconds),
            [CallbackForUnknownNumbersKey] = SettingsValueParser.ToStoredValue(settings.CallbackForUnknownNumbers)
        };
    }

    /// <summary>Reads settings from stored values.</summary>
    /// <param name="read">Returns the stored value of a key, or <c>null</c> if none is stored.</param>
    /// <param name="logger">Receives a warning for every invalid stored value.</param>
    public static AppSettings FromStoredValues(Func<string, string?> read, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(logger);

        var simpleView = Read(read, SimpleViewKey, Defaults.SimpleView, SettingsValueParser.TryParseFlag, logger);

        // Settings of versions before issue #76 have no mode yet: the simple view used to hide the three-dot buttons.
        var interactionFallback = InteractionModePolicy.MigrateFromSimpleView(simpleView);

        return new AppSettings(
            Read(read, ThemeKey, Defaults.Theme, SettingsValueParser.TryParse, logger),
            Read(read, ContrastKey, Defaults.Contrast, SettingsValueParser.TryParse, logger),
            Read(read, TextScaleKey, Defaults.TextScale, SettingsValueParser.TryParse, logger),
            Read(read, DynamicColorsKey, Defaults.UseDynamicColors, SettingsValueParser.TryParseFlag, logger),
            Read(read, MuteCardTonesKey, Defaults.MuteCardTones, SettingsValueParser.TryParseFlag, logger),
            Read(read, MinimumCallSecondsKey, Defaults.MinimumCallSeconds, InRange(EvaluationLimits.IsValidMinimumCallSeconds), logger),
            Read(read, MinimumTripMinutesKey, Defaults.MinimumTripMinutes, InRange(EvaluationLimits.IsValidMinimumTripMinutes), logger),
            Read(read, MinimumTripMetersKey, Defaults.MinimumTripMeters, InRange(EvaluationLimits.IsValidMinimumTripMeters), logger),
            simpleView,
            Read(read, HelpButtonStyleKey, Defaults.HelpButtonStyle, SettingsValueParser.TryParse, logger),
            Read(read, StartInKioskModeKey, Defaults.StartInKioskMode, SettingsValueParser.TryParseFlag, logger),
            Read(read, EnableHomeLauncherKey, Defaults.EnableHomeLauncher, SettingsValueParser.TryParseFlag, logger),
            Read(read, ShowTamagotchiKey, Defaults.ShowTamagotchi, SettingsValueParser.TryParseFlag, logger),
            Read(read, TamagotchiAllowGrumpyMoodKey, Defaults.TamagotchiAllowGrumpyMood, SettingsValueParser.TryParseFlag, logger),
            Read(read, CallNoteReminderChannelKey, Defaults.CallNoteReminderChannel, SettingsValueParser.TryParse, logger),
            Read(read, DemoModeKey, Defaults.DemoMode, SettingsValueParser.TryParseFlag, logger),
            Read(read, PhotoPoolSizeKey, Defaults.PhotoPoolSize, InRange(PhotoPoolSize.IsValid), logger),
            Read(read, DailyCheckInsKey, Defaults.DailyCheckIns, SettingsValueParser.TryParseFlag, logger),
            Read(read, AppOpenGreetingKey, Defaults.AppOpenGreeting, SettingsValueParser.TryParse, logger),
            Read(read, GentleHapticsKey, Defaults.GentleHaptics, SettingsValueParser.TryParseFlag, logger),
            Read(read, QuietHoursKey, Defaults.QuietHours, SettingsValueParser.TryParse, logger),
            Read(read, MorningRoutineKey, Defaults.MorningRoutine, SettingsValueParser.TryParseFlag, logger),
            Read(read, MorningRoutineMinutesKey, Defaults.MorningRoutineMinutes, InRange(AppSettings.IsValidMorningRoutineMinutes), logger),
            Read(read, CheckInsPerDayKey, Defaults.CheckInsPerDay, InRange(AppSettings.IsValidCheckInsPerDay), logger),
            Read(read, PlaceAddPermissionKey, Defaults.PlaceAddPermission, SettingsValueParser.TryParse, logger),
            Read(read, InteractionModeKey, interactionFallback, SettingsValueParser.TryParse, logger),
            Read(read, ShowOtherContactsKey, Defaults.ShowOtherContacts, SettingsValueParser.TryParseFlag, logger),
            Read(read, AllowContactEditingKey, Defaults.AllowContactEditing, SettingsValueParser.TryParseFlag, logger),
            Read(read, AutoReadGameInstructionsKey, Defaults.AutoReadGameInstructions, SettingsValueParser.TryParseFlag, logger),
            Read(read, ButtonPresentationKey, Defaults.ButtonPresentation, SettingsValueParser.TryParse, logger),
            Read(read, ShortCallSecondsKey, Defaults.ShortCallSeconds, InRange(CallRules.IsValidShortCallSeconds), logger),
            Read(read, CallbackForUnknownNumbersKey, Defaults.CallbackForUnknownNumbers, SettingsValueParser.TryParseFlag, logger));
    }

    private delegate bool Parser<T>(string stored, out T value);

    /// <summary>Parses a stored number and accepts it only within the allowed range.</summary>
    private static Parser<int> InRange(Func<int, bool> isValid) =>
        (string stored, out int value) => SettingsValueParser.TryParseNumber(stored, out value) && isValid(value);

    private static T Read<T>(Func<string, string?> read, string key, T fallback, Parser<T> parse, ILogger logger)
    {
        var stored = read(key);
        if (stored is null)
        {
            return fallback;
        }

        if (parse(stored, out var value))
        {
            return value;
        }

        logger.LogWarning("Invalid stored value '{Value}' for {Key}; using {Fallback}", stored, key, fallback);
        return fallback;
    }
}
