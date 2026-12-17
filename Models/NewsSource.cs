namespace Erinnerfant.Models;

/// <summary>
/// A pre-configured DACH or custom user RSS/Atom news source (issue #120), with an optional homepage URL for site tiles (issue #123).
/// </summary>
/// <param name="Id">Stable unique identifier of the source.</param>
/// <param name="Name">Human-readable display name.</param>
/// <param name="FeedUrl">Absolute HTTP or HTTPS URL of the RSS or Atom feed.</param>
/// <param name="Country">Country group or <see cref="NewsCountry.Custom"/>.</param>
/// <param name="IsPreconfigured"><see langword="true"/> for built-in DACH sources; <see langword="false"/> for custom feeds.</param>
/// <param name="IsEnabled">Whether the user or caregiver has explicitly enabled this source.</param>
/// <param name="AttributionText">Source attribution displayed next to every article from this source.</param>
/// <param name="TermsHintKey">Optional resource key of the short terms-of-use hint shown in settings.</param>
/// <param name="HomepageUrl">Optional HTTP(S) homepage URL of the news site, used for site tiles (issue #123).</param>
public sealed record NewsSource(
    string Id,
    string Name,
    string FeedUrl,
    NewsCountry Country,
    bool IsPreconfigured,
    bool IsEnabled,
    string AttributionText,
    string? TermsHintKey = null,
    string? HomepageUrl = null);
