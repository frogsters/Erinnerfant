using Erinnerfant.Models;

namespace Erinnerfant.Services.News;

/// <summary>
/// One chip of the news page source filter: either "Alle" (<see cref="SourceId"/> is <see langword="null"/>)
/// or one enabled news source (issue #122).
/// </summary>
/// <param name="SourceId">Identifier of the filtered source, or <see langword="null"/> for all sources.</param>
/// <param name="Label">Display label of the chip.</param>
public sealed record NewsSourceFilterChip(string? SourceId, string Label);

/// <summary>
/// Pure, in-memory filter rules for the source chips on the news page (issue #122).
/// </summary>
public static class NewsSourceFilter
{
    /// <summary>Minimum number of enabled sources before the chip row is shown at all.</summary>
    public const int MinimumSourcesForChips = 2;

    /// <summary>Returns whether the chip row is shown for <paramref name="enabledSourceCount"/> enabled sources.</summary>
    public static bool ShouldShowChips(int enabledSourceCount) => enabledSourceCount >= MinimumSourcesForChips;

    /// <summary>
    /// Builds the chip list: "Alle" followed by one chip per enabled source in its configured order,
    /// or an empty list when fewer than <see cref="MinimumSourcesForChips"/> sources are enabled.
    /// </summary>
    public static IReadOnlyList<NewsSourceFilterChip> BuildChips(IReadOnlyList<NewsSource> enabledSources, string allLabel)
    {
        ArgumentNullException.ThrowIfNull(enabledSources);
        if (!ShouldShowChips(enabledSources.Count))
        {
            return [];
        }

        var chips = new List<NewsSourceFilterChip>(enabledSources.Count + 1) { new(null, allLabel) };
        chips.AddRange(enabledSources.Select(s => new NewsSourceFilterChip(s.Id, s.Name)));
        return chips;
    }

    /// <summary>
    /// Keeps <paramref name="selectedSourceId"/> when the chip row is shown and that source is still enabled;
    /// otherwise falls back to "Alle" (<see langword="null"/>).
    /// </summary>
    public static string? ResolveSelection(string? selectedSourceId, IReadOnlyList<NewsSource> enabledSources)
    {
        ArgumentNullException.ThrowIfNull(enabledSources);
        if (selectedSourceId is null || !ShouldShowChips(enabledSources.Count))
        {
            return null;
        }

        return enabledSources.Any(s => string.Equals(s.Id, selectedSourceId, StringComparison.Ordinal))
            ? selectedSourceId
            : null;
    }

    /// <summary>Returns the articles of <paramref name="sourceId"/>, or all articles when it is <see langword="null"/>.</summary>
    public static IReadOnlyList<T> Apply<T>(IReadOnlyList<T> articles, Func<T, string> sourceIdSelector, string? sourceId)
    {
        ArgumentNullException.ThrowIfNull(articles);
        ArgumentNullException.ThrowIfNull(sourceIdSelector);
        return sourceId is null
            ? articles
            : articles.Where(a => string.Equals(sourceIdSelector(a), sourceId, StringComparison.Ordinal)).ToList();
    }
}
