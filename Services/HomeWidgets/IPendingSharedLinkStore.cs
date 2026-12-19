namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Raw plain-text payload received from an external Android <c>ACTION_SEND</c> share intent (issue #161).
/// </summary>
public sealed record PendingExternalShare(string? RawText, string? Subject);

/// <summary>
/// Validated web link waiting to be confirmed and saved on <c>SaveWebShortcutPage</c> (issue #161).
/// </summary>
public sealed record PendingShortcutDraft(Uri Url, string SuggestedTitle);

/// <summary>
/// Coordinates pending shared links between Android intents, lock/PIN screens, and <c>SaveWebShortcutPage</c> (issue #161).
/// </summary>
public interface IPendingSharedLinkStore
{
    /// <summary>Raised whenever a new external share arrives and awaits processing by the UI.</summary>
    event EventHandler? ExternalSharePendingChanged;

    /// <summary>Gets a value indicating whether an external share is waiting to be processed.</summary>
    bool HasPendingExternalShare { get; }

    /// <summary>Enqueues an incoming external share payload and notifies listeners.</summary>
    void SetExternalShare(string? rawText, string? subject);

    /// <summary>Takes and clears the waiting external share payload if one exists.</summary>
    bool TryTakeExternalShare(out PendingExternalShare? share);

    /// <summary>Stores a validated link draft to be opened in <c>SaveWebShortcutPage</c>.</summary>
    void SetDraft(PendingShortcutDraft draft);

    /// <summary>Takes and clears the waiting shortcut draft if one exists.</summary>
    bool TryTakeDraft(out PendingShortcutDraft? draft);

    /// <summary>Clears any waiting shortcut draft.</summary>
    void ClearDraft();
}
