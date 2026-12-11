namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The daily invitation to a short game sequence (issues #26, #27): a sequential task card of the card system (#24) that
/// shows the progress, e.g. "2 von 5 erledigt", until the sequence is done. It cannot be swiped away, only parked with
/// "Später"; there is no obligation to play.
/// </summary>
public interface IQuizInvitationService
{
    /// <summary>
    /// Publishes or updates today's invitation card with the current progress, completes it once the sequence is done
    /// and retires the cards of earlier days.
    /// </summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task RefreshAsync(CancellationToken cancellationToken = default);
}
