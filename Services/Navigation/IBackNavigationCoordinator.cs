namespace Erinnerfant.Services.Navigation;

/// <summary>
/// Decides what the Android back button does once neither the visible page (closing its overlays and dialogs) nor the
/// page stack of the shell (closing a sub-page) has handled it (issue #59).
/// </summary>
public interface IBackNavigationCoordinator
{
    /// <summary>Records a completed shell navigation in the navigation history.</summary>
    /// <param name="location">The current shell location.</param>
    void OnNavigated(string? location);

    /// <summary>
    /// Handles the back button on a top-level page by returning to the page the user came from.
    /// </summary>
    /// <param name="currentLocation">The current shell location.</param>
    /// <returns>
    /// <c>true</c> when a navigation back was started; <c>false</c> to keep the system behavior, i.e. on the start page
    /// (so the kiosk and home app rules stay in charge) and while the lock screen is shown.
    /// </returns>
    bool TryHandleBack(string? currentLocation);
}
