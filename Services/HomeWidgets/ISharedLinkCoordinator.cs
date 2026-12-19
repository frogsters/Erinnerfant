namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Orchestrates incoming external browser links and in-app WebView links into the save-shortcut flow,
/// enforcing caregiver PIN protection when configured (issue #161).
/// </summary>
public interface ISharedLinkCoordinator
{
    /// <summary>
    /// Processes a pending external share from <see cref="IPendingSharedLinkStore"/>: validates the URL,
    /// prompts for the caregiver PIN when configured and locked, or opens the save page directly.
    /// </summary>
    Task ProcessPendingExternalShareAsync();

    /// <summary>
    /// Opens the save-shortcut flow for an already-validated in-app web page URL.
    /// </summary>
    Task OpenSaveFlowAsync(Uri url, string? suggestedTitle);
}
