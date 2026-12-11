namespace Erinnerfant.Services.Features;

/// <summary>
/// The packages and features the app knows, with their defaults for a new installation.
/// </summary>
/// <remarks>
/// The catalog is the single source of truth for seeding: packages and features missing in the
/// database are added with these defaults, existing ones keep the admin's choice. In the MVP every
/// package is on except <see cref="FeaturePackageNames.AiHelper"/>.
/// </remarks>
public static class FeatureCatalog
{
    /// <summary>Gets all packages in display order.</summary>
    public static IReadOnlyList<FeaturePackageDefinition> Packages { get; } = new[]
    {
        new FeaturePackageDefinition(
            FeaturePackageNames.Base,
            IsEnabledByDefault: true,
            new[] { FeatureNames.DailyLog, FeatureNames.Diary, FeatureNames.Appointments, FeatureNames.Lists, FeatureNames.VoiceInput, FeatureNames.EmergencyHelp }),
        new FeaturePackageDefinition(
            FeaturePackageNames.MemoryPlus,
            IsEnabledByDefault: true,
            new[] { FeatureNames.ListDiaryEvents, FeatureNames.Games }),
        new FeaturePackageDefinition(
            FeaturePackageNames.Family,
            IsEnabledByDefault: true,
            new[] { FeatureNames.DeviceCalendar, FeatureNames.CallLog, FeatureNames.Places, FeatureNames.Contacts }),
        new FeaturePackageDefinition(
            FeaturePackageNames.AiHelper,
            IsEnabledByDefault: false,
            new[] { FeatureNames.AiGenerateQuestions, FeatureNames.AiSimplifyText, FeatureNames.AiImproveSpeech, FeatureNames.AiOcr })
    };

    /// <summary>Gets the package containing <paramref name="featureName"/>, or <c>null</c> for unknown features.</summary>
    public static FeaturePackageDefinition? FindPackageOf(string featureName) =>
        Packages.FirstOrDefault(p => p.Features.Contains(featureName, StringComparer.Ordinal));
}

/// <summary>
/// Definition of a feature package in the <see cref="FeatureCatalog"/>.
/// </summary>
/// <param name="Name">Package key, see <see cref="FeaturePackageNames"/>.</param>
/// <param name="IsEnabledByDefault">Whether the package and its features are on in a new installation.</param>
/// <param name="Features">Feature keys of the package in display order, see <see cref="FeatureNames"/>.</param>
public sealed record FeaturePackageDefinition(string Name, bool IsEnabledByDefault, IReadOnlyList<string> Features);
