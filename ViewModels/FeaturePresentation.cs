using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Features;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Localized names and descriptions of the feature packages and features.
/// </summary>
public static class FeaturePresentation
{
    /// <summary>Gets the localized name of a package, see <see cref="FeaturePackageNames"/>.</summary>
    public static string GetPackageTitle(string packageName) => packageName switch
    {
        FeaturePackageNames.Base => AppResources.FeaturePackageBaseTitle,
        FeaturePackageNames.MemoryPlus => AppResources.FeaturePackageMemoryPlusTitle,
        FeaturePackageNames.Family => AppResources.FeaturePackageFamilyTitle,
        FeaturePackageNames.AiHelper => AppResources.FeaturePackageAiHelperTitle,
        _ => throw new ArgumentOutOfRangeException(nameof(packageName), packageName, "Unknown feature package.")
    };

    /// <summary>Gets the localized description of a package.</summary>
    public static string GetPackageDescription(string packageName) => packageName switch
    {
        FeaturePackageNames.Base => AppResources.FeaturePackageBaseDescription,
        FeaturePackageNames.MemoryPlus => AppResources.FeaturePackageMemoryPlusDescription,
        FeaturePackageNames.Family => AppResources.FeaturePackageFamilyDescription,
        FeaturePackageNames.AiHelper => AppResources.FeaturePackageAiHelperDescription,
        _ => throw new ArgumentOutOfRangeException(nameof(packageName), packageName, "Unknown feature package.")
    };

    /// <summary>Gets an additional note on a package, e.g. the planned billing, or <c>null</c>.</summary>
    public static string? GetPackageNote(string packageName) =>
        packageName == FeaturePackageNames.AiHelper ? AppResources.FeaturePackageAiHelperNote : null;

    /// <summary>Gets the localized name of a feature, see <see cref="FeatureNames"/>.</summary>
    public static string GetFeatureTitle(string featureName) => featureName switch
    {
        FeatureNames.DailyLog => AppResources.FeatureDailyLogTitle,
        FeatureNames.Diary => AppResources.FeatureDiaryTitle,
        FeatureNames.Appointments => AppResources.FeatureAppointmentsTitle,
        FeatureNames.Lists => AppResources.FeatureListsTitle,
        FeatureNames.VoiceInput => AppResources.FeatureVoiceInputTitle,
        FeatureNames.EmergencyHelp => AppResources.FeatureEmergencyHelpTitle,
        FeatureNames.ListDiaryEvents => AppResources.FeatureListDiaryEventsTitle,
        FeatureNames.DeviceCalendar => AppResources.FeatureDeviceCalendarTitle,
        FeatureNames.CallLog => AppResources.FeatureCallLogTitle,
        FeatureNames.Places => AppResources.FeaturePlacesTitle,
        FeatureNames.Contacts => AppResources.FeatureContactsTitle,
        FeatureNames.Games => AppResources.FeatureGamesTitle,
        FeatureNames.AiGenerateQuestions => AppResources.FeatureAiGenerateQuestionsTitle,
        FeatureNames.AiSimplifyText => AppResources.FeatureAiSimplifyTextTitle,
        FeatureNames.AiImproveSpeech => AppResources.FeatureAiImproveSpeechTitle,
        FeatureNames.AiOcr => AppResources.FeatureAiOcrTitle,
        _ => throw new ArgumentOutOfRangeException(nameof(featureName), featureName, "Unknown feature.")
    };
}
