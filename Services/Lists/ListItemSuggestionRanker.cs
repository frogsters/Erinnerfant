using Erinnerfant.Models;

namespace Erinnerfant.Services.Lists;

/// <summary>
/// Picks entry suggestions from earlier list entries for the text typed so far.
/// </summary>
/// <remarks>
/// Ranking: texts starting with the query first, then texts with a word starting with it, then any other
/// match; within each group texts used in lists of the same type first, then the most frequent, then the
/// most recently used. Texts differing only in casing are merged and shown in their most common casing.
/// </remarks>
public static class ListItemSuggestionRanker
{
    private static readonly char[] WordSeparators = [' ', '-', '/', ',', '(', '.'];

    private enum MatchKind
    {
        Prefix,
        WordPrefix,
        Substring
    }

    /// <summary>Ranks <paramref name="usage"/> for <paramref name="query"/>.</summary>
    /// <param name="usage">Text usage of earlier entries.</param>
    /// <param name="listType">Type of the list the entry is added to.</param>
    /// <param name="query">Text typed so far; no suggestions while it is empty or whitespace.</param>
    /// <param name="excludedTexts">Texts never to suggest, compared case-insensitively.</param>
    /// <param name="maxResults">Maximum number of suggestions.</param>
    /// <returns>The suggestions, best first.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxResults"/> is not positive.</exception>
    public static IReadOnlyList<string> Rank(
        IEnumerable<ListItemTextUsage> usage,
        ListType listType,
        string? query,
        IEnumerable<string> excludedTexts,
        int maxResults)
    {
        ArgumentNullException.ThrowIfNull(usage);
        ArgumentNullException.ThrowIfNull(excludedTexts);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxResults);

        var term = query?.Trim();
        if (string.IsNullOrEmpty(term))
        {
            return [];
        }

        var excluded = new HashSet<string>(excludedTexts.Select(t => t.Trim()), StringComparer.OrdinalIgnoreCase);

        return usage
            .Where(u => !string.IsNullOrWhiteSpace(u.Text))
            .GroupBy(u => u.Text.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(g => !excluded.Contains(g.Key))
            .Select(g => (Candidate: ToCandidate(g, listType), Match: GetMatch(g.Key, term)))
            .Where(c => c.Match is not null)
            .OrderBy(c => c.Match)
            .ThenByDescending(c => c.Candidate.SameTypeCount > 0)
            .ThenByDescending(c => c.Candidate.UseCount)
            .ThenByDescending(c => c.Candidate.LastUsedAt)
            .ThenBy(c => c.Candidate.Text, StringComparer.OrdinalIgnoreCase)
            .Take(maxResults)
            .Select(c => c.Candidate.Text)
            .ToArray();
    }

    private static Candidate ToCandidate(IEnumerable<ListItemTextUsage> variants, ListType listType)
    {
        var all = variants.ToArray();
        var text = all
            .GroupBy(u => u.Text.Trim(), StringComparer.Ordinal)
            .OrderByDescending(g => g.Sum(u => u.UseCount))
            .ThenByDescending(g => g.Max(u => u.LastUsedAt))
            .ThenBy(g => g.Key, StringComparer.Ordinal)
            .First()
            .Key;

        return new Candidate(
            text,
            all.Sum(u => u.UseCount),
            all.Where(u => u.ListType == listType).Sum(u => u.UseCount),
            all.Max(u => u.LastUsedAt));
    }

    private static MatchKind? GetMatch(string text, string term)
    {
        var index = text.IndexOf(term, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            return null;
        }

        if (index == 0)
        {
            return MatchKind.Prefix;
        }

        return HasWordStartingWith(text, term) ? MatchKind.WordPrefix : MatchKind.Substring;
    }

    private static bool HasWordStartingWith(string text, string term)
    {
        for (var i = 1; i < text.Length; i++)
        {
            if (Array.IndexOf(WordSeparators, text[i - 1]) >= 0
                && text.AsSpan(i).StartsWith(term, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private sealed record Candidate(string Text, int UseCount, int SameTypeCount, DateTime LastUsedAt);
}
