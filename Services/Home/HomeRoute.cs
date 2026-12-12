namespace Erinnerfant.Services.Home;

/// <summary>
/// Recognizes the start page and the Android home button request.
/// </summary>
public static class HomeRoute
{
    /// <summary>Intent action of the home button press (<c>Intent.ActionMain</c>).</summary>
    public const string MainAction = "android.intent.action.MAIN";

    /// <summary>Intent category of the home button press (<c>Intent.CategoryHome</c>).</summary>
    public const string HomeCategory = "android.intent.category.HOME";

    /// <summary>Tells whether <paramref name="location"/> is the start page itself, without any sub-page on top.</summary>
    public static bool IsStartPage(string? location) =>
        string.Equals(location?.Trim('/'), Routes.Main, StringComparison.Ordinal);

    /// <summary>Tells whether <paramref name="location"/> belongs to the start page tab, with or without sub-pages.</summary>
    public static bool IsInStartTab(string? location) =>
        string.Equals(location?.Trim('/').Split('/')[0], Routes.Main, StringComparison.Ordinal);

    /// <summary>
    /// Tells whether a launch intent is the press of the home button, which reaches the main activity while Erinnerfant is the
    /// home app (<c>MAIN</c> + <c>HOME</c>). Other launches, such as the notification of a call note or an app icon, and the
    /// reopening from the recent apps list (<paramref name="launchedFromHistory"/>) are not.
    /// </summary>
    public static bool IsHomeButtonIntent(string? action, IEnumerable<string>? categories, bool launchedFromHistory) =>
        !launchedFromHistory
        && string.Equals(action, MainAction, StringComparison.Ordinal)
        && categories is not null
        && categories.Contains(HomeCategory, StringComparer.Ordinal);
}
