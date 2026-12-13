namespace Erinnerfant.Services.Navigation;

/// <summary>
/// Remembers the order in which the top-level pages were visited, so the back button on such a page returns to the page
/// the user came from instead of leaving the app (issue #59).
/// </summary>
/// <remarks>
/// The start page is the root of the history: visiting it forgets everything before. Sub-pages pushed on top of a
/// top-level page are not recorded, as the page stack of the shell already takes them back.
/// </remarks>
public interface INavigationHistory
{
    /// <summary>Records the location the shell has just navigated to.</summary>
    /// <param name="location">The current shell location such as <c>//DiaryPage</c>.</param>
    void Record(string? location);

    /// <summary>
    /// Leaves the top-level page of <paramref name="currentLocation"/> and gets the top-level route to return to: the page
    /// visited before, or the start page when nothing else is known.
    /// </summary>
    /// <param name="currentLocation">The current shell location.</param>
    /// <returns>The route to navigate to, or <c>null</c> on the start page itself, where the back button keeps its system behavior.</returns>
    string? TakeBackTarget(string? currentLocation);

    /// <summary>Forgets every visited page.</summary>
    void Clear();
}
