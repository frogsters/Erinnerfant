namespace Erinnerfant.Services.Calls;

/// <summary>
/// Keeps the callback task cards in step with the recorded calls (issue #153).
/// </summary>
public interface ICallbackSuggestionService
{
    /// <summary>
    /// Publishes a card for every person whose latest missed or unanswered call was not followed by a conversation,
    /// and completes the callback cards that are no longer due. Never throws.
    /// </summary>
    Task RefreshAsync(CancellationToken cancellationToken = default);
}
