using System.Text.Json;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.News;

/// <summary>
/// Serializes and deserializes enabled pre-configured news sources and custom RSS/Atom feeds (issue #120).
/// </summary>
public static class NewsSettingsStorage
{
    /// <summary>Preference key holding the comma-separated IDs of enabled pre-configured sources; missing means all off.</summary>
    public const string EnabledPreconfiguredKey = "news.enabledPreconfigured";

    /// <summary>Preference key holding the JSON array of user-added custom feeds.</summary>
    public const string CustomFeedsKey = "news.customFeeds";

    private const char Separator = ',';

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>Reads the set of enabled pre-configured source IDs from a stored string; empty/missing means none.</summary>
    public static HashSet<string> ReadEnabledPreconfigured(string? stored, ILogger? logger = null)
    {
        var enabled = new HashSet<string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(stored))
        {
            return enabled;
        }

        foreach (var raw in stored.Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (NewsSourceCatalog.FindById(raw) is not null)
            {
                enabled.Add(raw);
            }
            else
            {
                logger?.LogWarning("Ignoring unknown pre-configured news source id '{SourceId}'", raw);
            }
        }

        return enabled;
    }

    /// <summary>Serializes the enabled pre-configured source IDs in canonical catalog order.</summary>
    public static string WriteEnabledPreconfigured(IEnumerable<string> enabledIds)
    {
        ArgumentNullException.ThrowIfNull(enabledIds);
        var set = new HashSet<string>(enabledIds, StringComparer.Ordinal);
        var ordered = NewsSourceCatalog.Preconfigured
            .Where(source => set.Contains(source.Id))
            .Select(source => source.Id);
        return string.Join(Separator, ordered);
    }

    /// <summary>Reads custom user feeds from a stored JSON array, dropping malformed entries cleanly.</summary>
    public static List<NewsSource> ReadCustomFeeds(string? stored, ILogger? logger = null)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return [];
        }

        try
        {
            var records = JsonSerializer.Deserialize<List<CustomFeedRecord>>(stored, JsonOptions);
            if (records is null)
            {
                return [];
            }

            var result = new List<NewsSource>();
            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var record in records)
            {
                if (string.IsNullOrWhiteSpace(record.Id)
                    || string.IsNullOrWhiteSpace(record.Name)
                    || !NewsFeedUrlValidator.TryNormalizeHttpUri(record.FeedUrl, out var uri)
                    || uri is null
                    || !seenIds.Add(record.Id))
                {
                    logger?.LogWarning("Ignoring invalid stored custom news feed '{FeedName}'", record.Name);
                    continue;
                }

                var trimmedName = record.Name.Trim();
                result.Add(new NewsSource(
                    record.Id,
                    trimmedName,
                    uri.AbsoluteUri,
                    NewsCountry.Custom,
                    IsPreconfigured: false,
                    IsEnabled: record.IsEnabled,
                    AttributionText: trimmedName));
            }

            return result;
        }
        catch (JsonException ex)
        {
            logger?.LogWarning(ex, "Could not parse stored custom news feeds; starting with an empty list");
            return [];
        }
    }

    /// <summary>Serializes custom user feeds to a JSON string.</summary>
    public static string WriteCustomFeeds(IEnumerable<NewsSource> customFeeds)
    {
        ArgumentNullException.ThrowIfNull(customFeeds);
        var records = customFeeds
            .Where(f => !f.IsPreconfigured)
            .Select(f => new CustomFeedRecord(f.Id, f.Name, f.FeedUrl, f.IsEnabled))
            .ToList();
        return JsonSerializer.Serialize(records, JsonOptions);
    }

    private sealed record CustomFeedRecord(string Id, string Name, string FeedUrl, bool IsEnabled);
}
