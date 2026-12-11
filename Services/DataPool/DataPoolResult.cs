namespace Erinnerfant.Services.DataPool;

/// <summary>
/// The entries of a data pool query, ordered chronologically, and the sources that could not be read.
/// </summary>
/// <param name="Entries">The entries, ordered by local time.</param>
/// <param name="FailedSources">The sources that failed; their entries are missing, all others are complete.</param>
public sealed record DataPoolResult(IReadOnlyList<DataPoolEntry> Entries, IReadOnlyList<DataPoolSourceKind> FailedSources)
{
    /// <summary>Gets an empty, complete result.</summary>
    public static DataPoolResult Empty { get; } = new([], []);

    /// <summary>Gets a value indicating whether every enabled source could be read.</summary>
    public bool IsComplete => FailedSources.Count == 0;

    /// <summary>Gets the entries of one local day, in chronological order.</summary>
    public IReadOnlyList<DataPoolEntry> ForDay(DateOnly day) => Entries.Where(e => e.Day == day).ToList();
}
