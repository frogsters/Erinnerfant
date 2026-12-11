namespace Erinnerfant.Services.Photos;

/// <summary>
/// Chooses the own photos of the pool: screenshots are left out first, then the newest photos are taken, so a
/// screenshot never uses up a place of the configured pool size.
/// </summary>
public static class PhotoPoolSelector
{
    /// <summary>Selects the newest photos that are not screenshots.</summary>
    /// <param name="candidates">The own photos of all sources, in any order.</param>
    /// <param name="limit">The most photos to take, or <c>null</c> for all of them.</param>
    public static IReadOnlyList<PhotoCandidate> SelectNewest(IEnumerable<PhotoCandidate> candidates, int? limit)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        var newest = candidates
            .Where(c => !string.IsNullOrWhiteSpace(c.Source) && !ScreenshotFilter.IsScreenshot(c))
            .DistinctBy(c => c.Source, StringComparer.Ordinal)
            .OrderByDescending(c => c.AddedAt);
        return (limit is { } max ? newest.Take(Math.Max(0, max)) : newest).ToList();
    }
}
