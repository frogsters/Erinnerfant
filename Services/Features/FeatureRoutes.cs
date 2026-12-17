namespace Erinnerfant.Services.Features;

/// <summary>
/// Maps pages to the feature they belong to, so menu, start page and navigation hide and block pages
/// of disabled features.
/// </summary>
public static class FeatureRoutes
{
    private static readonly Dictionary<string, string> RequiredFeatures = new(StringComparer.Ordinal)
    {
        [Routes.LogEvent] = FeatureNames.DailyLog,
        [Routes.Diary] = FeatureNames.Diary,
        [Routes.Appointments] = FeatureNames.Appointments,
        [Routes.Lists] = FeatureNames.Lists,
        [Routes.CreateList] = FeatureNames.Lists,
        [Routes.ListDetail] = FeatureNames.Lists,
        [Routes.CallNote] = FeatureNames.CallLog,
        [Routes.Places] = FeatureNames.Places,
        [Routes.PlacesOverview] = FeatureNames.Places,
        [Routes.PlaceAdd] = FeatureNames.Places,
        [Routes.PlaceEdit] = FeatureNames.Places,
        [Routes.VehicleEdit] = FeatureNames.Places,
        [Routes.Contacts] = FeatureNames.Contacts,
        [Routes.ContactEdit] = FeatureNames.Contacts,
        [Routes.ContactsTab] = FeatureNames.Contacts,
        [Routes.PhoneContactEdit] = FeatureNames.Contacts,
        [Routes.EmergencySettings] = FeatureNames.EmergencyHelp,
        [Routes.Games] = FeatureNames.Games,
        [Routes.ImagePuzzle] = FeatureNames.Games,
        [Routes.FindHugo] = FeatureNames.Games,
        [Routes.DiceQuiz] = FeatureNames.Games,
        [Routes.MorningRoutine] = FeatureNames.Diary
    };

    /// <summary>Gets the feature <paramref name="route"/> belongs to, or <c>null</c> for pages that are always available.</summary>
    /// <param name="route">A single route name, see <see cref="Routes"/>.</param>
    public static string? GetRequiredFeature(string route) => RequiredFeatures.GetValueOrDefault(route);

    /// <summary>
    /// Gets a value indicating whether every segment of a Shell location such as
    /// <c>//ListsPage/ListDetailPage?listId=…</c> belongs to an enabled feature.
    /// </summary>
    public static bool IsAvailable(string? location, IFeatureFlagService features)
    {
        ArgumentNullException.ThrowIfNull(features);
        if (string.IsNullOrEmpty(location))
        {
            return true;
        }

        var path = location.Split('?', 2)[0];
        return path.Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(GetRequiredFeature)
            .All(feature => feature is null || features.IsEnabled(feature));
    }
}
