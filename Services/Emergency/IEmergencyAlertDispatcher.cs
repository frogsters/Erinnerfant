namespace Erinnerfant.Services.Emergency;

/// <summary>
/// Stores a help request and sends it with the position to all admin contacts of the household.
/// </summary>
public interface IEmergencyAlertDispatcher
{
    /// <summary>
    /// Stores the request and sends it to every person with the admin role. Never throws: problems are
    /// reported as <see cref="Models.EmergencyAlertStatus.QueuedOffline"/> or <see cref="Models.EmergencyAlertStatus.Failed"/>.
    /// </summary>
    /// <param name="location">The position, or <c>null</c> if none was available; the request is sent anyway.</param>
    /// <param name="message">Optional message for the recipients.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    Task<EmergencyDispatchResult> DispatchAsync(EmergencyLocation? location, string? message, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends requests kept offline again if they are still recent (see <see cref="EmergencyOptions.QueuedAlertLifetime"/>).
    /// Never throws.
    /// </summary>
    /// <returns>The number of requests delivered.</returns>
    Task<int> RetryQueuedAsync(CancellationToken cancellationToken = default);

    /// <summary>Notes on a stored request that the first emergency contact was called. Never throws.</summary>
    Task MarkCallPlacedAsync(Guid alertId);
}
