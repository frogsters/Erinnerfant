using Erinnerfant.Models;

namespace Erinnerfant.Services.News;

/// <summary>
/// Persists the enabled state of pre-configured DACH news sources and custom user RSS/Atom feeds (issue #120).
/// </summary>
public interface INewsSettingsService
{
    /// <summary>Raised whenever a source is toggled, added, or removed.</summary>
    event EventHandler? Changed;

    /// <summary>Gets all pre-configured DACH sources (all off by default) followed by custom user feeds.</summary>
    IReadOnlyList<NewsSource> GetAllSources();

    /// <summary>Gets only the sources currently enabled by the user or caregiver.</summary>
    IReadOnlyList<NewsSource> GetEnabledSources();

    /// <summary>Enables or disables the source with <paramref name="sourceId"/>.</summary>
    void SetSourceEnabled(string sourceId, bool isEnabled);

    /// <summary>
    /// Validates and stores a new custom RSS/Atom feed (enabled immediately upon explicit addition).
    /// </summary>
    /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is blank or <paramref name="feedUrl"/> is not a valid HTTP(S) URL.</exception>
    NewsSource AddCustomFeed(string name, string feedUrl);

    /// <summary>Removes the custom feed with <paramref name="sourceId"/>; returns <see langword="false"/> if not found.</summary>
    bool RemoveCustomFeed(string sourceId);
}
