namespace Erinnerfant.Services.Places;

/// <summary>
/// Deletes raw trips with their positions once they are older than the configured retention. Condensed
/// place data (places, clusters, visits and visit counts) is kept for good.
/// </summary>
public interface IRawDataRetentionService
{
    /// <summary>Purges expired trips if the last purge is a day or more ago.</summary>
    /// <returns>The number of deleted trips.</returns>
    Task<int> PurgeIfDueAsync();

    /// <summary>Purges expired trips now, e.g. after the retention was shortened.</summary>
    /// <returns>The number of deleted trips.</returns>
    Task<int> PurgeAsync();
}
