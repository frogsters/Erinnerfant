namespace Erinnerfant.Services.Places;

/// <summary>
/// Turns raw positions into condensed place data: stays of at least ten minutes are counted per cluster,
/// and from the third visit a place with a generic name is suggested to the admin.
/// </summary>
public interface IPlaceLearningService
{
    /// <summary>
    /// Checks the raw positions not checked before for completed stays and records them. Positions of a
    /// stay that is still going on are checked again next time.
    /// </summary>
    /// <returns>The number of recorded stays.</returns>
    Task<int> ProcessPendingStaysAsync(CancellationToken cancellationToken = default);
}
