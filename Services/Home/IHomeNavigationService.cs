namespace Erinnerfant.Services.Home;

/// <summary>
/// Brings the app back to the start page (issue #52): the in-app "Start" entries and the Android home button always end
/// on <see cref="Routes.Main"/>, whatever tab, sub-page or modal page is open.
/// </summary>
public interface IHomeNavigationService
{
    /// <summary>
    /// Closes modal pages, empties the page stacks of all tabs and shows the start page. It does nothing while the
    /// user tier is locked, so the lock screen is never bypassed, and never throws.
    /// </summary>
    Task GoHomeAsync();

    /// <summary>
    /// Runs a home request that arrived before the shell was shown, e.g. a home press that recreated the activity
    /// (issue #147). Does nothing without such a request, and never throws.
    /// </summary>
    Task ApplyPendingHomeAsync();
}
