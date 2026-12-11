namespace Erinnerfant.Services.DataPool;

/// <summary>
/// Lets the admin exclude single data pool records (calls, trips and stays, logged events) from scoring and proactive
/// evaluation, or include them again (soft exclude, issues #22 and #26). Raw data is never deleted.
/// </summary>
public interface IScoringExclusionService
{
    /// <summary>Gets a value indicating whether the record behind <paramref name="entry"/> can be excluded.</summary>
    bool CanExclude(DataPoolEntry entry);

    /// <summary>Sets the soft-exclude flag of the record behind <paramref name="entry"/>. Never throws.</summary>
    /// <param name="entry">The data pool entry of the record.</param>
    /// <param name="isExcluded"><c>true</c> to exclude the record, <c>false</c> to include it again.</param>
    /// <returns><c>true</c> if the flag was stored.</returns>
    Task<bool> SetExcludedAsync(DataPoolEntry entry, bool isExcluded);
}
