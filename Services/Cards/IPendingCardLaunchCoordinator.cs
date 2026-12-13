namespace Erinnerfant.Services.Cards;

/// <summary>
/// Hands the tap on the notification of a card over to the UI, which opens its target once the shell is shown and the
/// user tier is unlocked (issue #86).
/// </summary>
public interface IPendingCardLaunchCoordinator
{
    /// <summary>Raised when a request was made; may be raised on any thread.</summary>
    event EventHandler? CardLaunchRequested;

    /// <summary>Gets a value indicating whether a request is waiting to be opened.</summary>
    bool HasPending { get; }

    /// <summary>Requests to open the target of a card; a newer request replaces an older one.</summary>
    /// <param name="cardId">The id of the tapped card.</param>
    void Request(Guid cardId);

    /// <summary>Takes the waiting request, so it is opened only once.</summary>
    /// <returns><c>true</c> if a request was waiting.</returns>
    bool TryTake(out Guid cardId);
}
