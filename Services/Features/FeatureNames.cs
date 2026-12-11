namespace Erinnerfant.Services.Features;

/// <summary>
/// Stable keys of the switchable features, queried with <see cref="IFeatureFlagService.IsEnabled"/>;
/// stored in the database, so existing values must never change.
/// </summary>
public static class FeatureNames
{
    /// <summary>Daily event log.</summary>
    public const string DailyLog = "DailyLog";

    /// <summary>Upcoming appointments.</summary>
    public const string Appointments = "Appointments";

    /// <summary>Simple lists.</summary>
    public const string Lists = "Lists";

    /// <summary>Speech input with the microphone button.</summary>
    public const string VoiceInput = "VoiceInput";

    /// <summary>Red help button on the start page sending the position to the admin contacts.</summary>
    public const string EmergencyHelp = "EmergencyHelp";

    /// <summary>Diary: the standalone diary page of the bottom navigation and the diary widget of the start page.</summary>
    public const string Diary = "Diary";

    /// <summary>
    /// Checked list entries become events of the diary. The key dates from the former spaced recall and stays,
    /// as it is stored; the recall feature itself ("Recall") was removed with issue #19.
    /// </summary>
    public const string ListDiaryEvents = "ListRecallEvents";

    /// <summary>Appointments read from the device calendar, e.g. a shared family calendar.</summary>
    public const string DeviceCalendar = "DeviceCalendar";

    /// <summary>Notes on phone calls: call log check with notification on Android, manual entry everywhere.</summary>
    public const string CallLog = "CallLog";

    /// <summary>Places: manual places, automatic place detection and vehicle trips from background location tracking.</summary>
    public const string Places = "Places";

    /// <summary>Contact groups: social contacts with an importance rating and gentle call reminders.</summary>
    public const string Contacts = "Contacts";

    /// <summary>Games: the games menu, the picture puzzle and the daily game invitation (issues #26, #27).</summary>
    public const string Games = "Games";

    /// <summary>AI helper: generate recall questions.</summary>
    public const string AiGenerateQuestions = "AiGenerateQuestions";

    /// <summary>AI helper: simplify texts.</summary>
    public const string AiSimplifyText = "AiSimplifyText";

    /// <summary>AI helper: clean up speech transcripts.</summary>
    public const string AiImproveSpeech = "AiImproveSpeech";

    /// <summary>AI helper: recognize text in photos of letters, documents or notes (OCR).</summary>
    public const string AiOcr = "AiOcr";
}
