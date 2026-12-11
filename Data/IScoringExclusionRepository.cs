using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// Sets the soft-exclude flag (<c>IsExcludedFromScoring</c>) of stored records without touching their raw data.
/// </summary>
public interface IScoringExclusionRepository
{
    /// <summary>
    /// Marks a record as excluded from scoring, or includes it again. Excluding the visit of a trip with the vehicle
    /// also excludes its <see cref="DriveTrip"/>.
    /// </summary>
    /// <param name="kind">The kind, and so the table, of the record.</param>
    /// <param name="id">The id of the record.</param>
    /// <param name="isExcluded"><c>true</c> to exclude the record, <c>false</c> to include it again.</param>
    /// <returns><c>true</c> if the record exists.</returns>
    Task<bool> SetExcludedAsync(ScoredRecordKind kind, Guid id, bool isExcluded);
}
