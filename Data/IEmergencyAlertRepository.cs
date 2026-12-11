using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence of the help requests, see <see cref="EmergencyAlertRecord"/>.
/// </summary>
public interface IEmergencyAlertRepository
{
    /// <summary>Inserts or updates a help request.</summary>
    Task SaveAsync(EmergencyAlertRecord alert);

    /// <summary>Gets a help request by id, or <c>null</c> if it does not exist.</summary>
    Task<EmergencyAlertRecord?> GetAsync(Guid id);

    /// <summary>Gets the latest help requests, newest first.</summary>
    /// <param name="maxCount">Maximum number of requests returned.</param>
    Task<IReadOnlyList<EmergencyAlertRecord>> GetRecentAsync(int maxCount);

    /// <summary>Gets the requests waiting for delivery that were triggered at or after <paramref name="sinceUtc"/>, oldest first.</summary>
    Task<IReadOnlyList<EmergencyAlertRecord>> GetQueuedAsync(DateTime sinceUtc);
}
