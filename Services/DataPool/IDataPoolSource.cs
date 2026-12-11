namespace Erinnerfant.Services.DataPool;

/// <summary>
/// One source of the <see cref="IDataPoolService"/>, e.g. the events or the calls. New kinds of everyday
/// data are added as further sources without touching the pool or its consumers.
/// </summary>
public interface IDataPoolSource
{
    /// <summary>Gets the kind of entries this source returns.</summary>
    DataPoolSourceKind Kind { get; }

    /// <summary>
    /// Gets the feature the source belongs to, see <see cref="Features.FeatureNames"/>; the pool skips the
    /// source while it is disabled. <c>null</c> for sources that are always read.
    /// </summary>
    string? RequiredFeature { get; }

    /// <summary>Reads the entries of the days in <paramref name="range"/>; may throw, the pool isolates failures.</summary>
    /// <param name="range">The local days to read.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<IReadOnlyList<DataPoolEntry>> GetEntriesAsync(DataPoolRange range, CancellationToken cancellationToken = default);
}
