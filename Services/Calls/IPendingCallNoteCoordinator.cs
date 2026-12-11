namespace Erinnerfant.Services.Calls;

/// <summary>
/// Hands a call note request from the notification over to the UI, which opens it once the shell is
/// shown and the user tier is unlocked.
/// </summary>
public interface IPendingCallNoteCoordinator
{
    /// <summary>Raised when a request was made; may be raised on any thread.</summary>
    event EventHandler? CallNoteRequested;

    /// <summary>Gets a value indicating whether a request is waiting to be opened.</summary>
    bool HasPending { get; }

    /// <summary>Requests to open the note page of a call; a newer request replaces an older one.</summary>
    void Request(Guid callRecordId);

    /// <summary>Takes the waiting request, so it is opened only once.</summary>
    /// <returns><c>true</c> if a request was waiting.</returns>
    bool TryTake(out Guid callRecordId);
}
