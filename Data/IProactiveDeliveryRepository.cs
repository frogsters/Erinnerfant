using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence of the <see cref="ProactiveDelivery"/> ledger of the periodic worker.
/// </summary>
public interface IProactiveDeliveryRepository
{
    /// <summary>Adds a delivery.</summary>
    Task AddAsync(ProactiveDelivery delivery);

    /// <summary>Gets the deliveries since <paramref name="fromUtc"/>, inclusive, oldest first.</summary>
    Task<IReadOnlyList<ProactiveDelivery>> GetSinceAsync(DateTime fromUtc);

    /// <summary>Deletes the deliveries before <paramref name="cutoffUtc"/>.</summary>
    /// <returns>The number of deleted deliveries.</returns>
    Task<int> PurgeBeforeAsync(DateTime cutoffUtc);
}
