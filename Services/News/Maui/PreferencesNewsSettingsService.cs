using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.News.Maui;

/// <summary>
/// <see cref="INewsSettingsService"/> backed by MAUI <see cref="Preferences"/> (issue #120).
/// All pre-configured DACH sources default to disabled until explicitly opted in.
/// </summary>
public sealed class PreferencesNewsSettingsService : INewsSettingsService
{
    private readonly ILogger<PreferencesNewsSettingsService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PreferencesNewsSettingsService"/> class.
    /// </summary>
    public PreferencesNewsSettingsService(ILogger<PreferencesNewsSettingsService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlyList<NewsSource> GetAllSources()
    {
        var enabledPreconfigured = NewsSettingsStorage.ReadEnabledPreconfigured(
            Preferences.Default.Get<string?>(NewsSettingsStorage.EnabledPreconfiguredKey, null),
            _logger);

        var result = new List<NewsSource>(NewsSourceCatalog.Preconfigured.Count);
        foreach (var source in NewsSourceCatalog.Preconfigured)
        {
            result.Add(source with { IsEnabled = enabledPreconfigured.Contains(source.Id) });
        }

        var custom = NewsSettingsStorage.ReadCustomFeeds(
            Preferences.Default.Get<string?>(NewsSettingsStorage.CustomFeedsKey, null),
            _logger);
        result.AddRange(custom);
        return result;
    }

    /// <inheritdoc />
    public IReadOnlyList<NewsSource> GetEnabledSources() =>
        GetAllSources().Where(s => s.IsEnabled).ToList();

    /// <inheritdoc />
    public void SetSourceEnabled(string sourceId, bool isEnabled)
    {
        if (string.IsNullOrWhiteSpace(sourceId))
        {
            return;
        }

        if (NewsSourceCatalog.FindById(sourceId) is not null)
        {
            var enabled = NewsSettingsStorage.ReadEnabledPreconfigured(
                Preferences.Default.Get<string?>(NewsSettingsStorage.EnabledPreconfiguredKey, null),
                _logger);
            var changed = isEnabled ? enabled.Add(sourceId) : enabled.Remove(sourceId);
            if (!changed)
            {
                return;
            }

            Preferences.Default.Set(
                NewsSettingsStorage.EnabledPreconfiguredKey,
                NewsSettingsStorage.WriteEnabledPreconfigured(enabled));
            Changed?.Invoke(this, EventArgs.Empty);
            return;
        }

        var custom = NewsSettingsStorage.ReadCustomFeeds(
            Preferences.Default.Get<string?>(NewsSettingsStorage.CustomFeedsKey, null),
            _logger);
        var index = custom.FindIndex(f => string.Equals(f.Id, sourceId, StringComparison.Ordinal));
        if (index < 0 || custom[index].IsEnabled == isEnabled)
        {
            return;
        }

        custom[index] = custom[index] with { IsEnabled = isEnabled };
        Preferences.Default.Set(NewsSettingsStorage.CustomFeedsKey, NewsSettingsStorage.WriteCustomFeeds(custom));
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public NewsSource AddCustomFeed(string name, string feedUrl)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(trimmedName))
        {
            throw new ArgumentException("Feed name must not be empty.", nameof(name));
        }

        if (!NewsFeedUrlValidator.TryNormalizeHttpUri(feedUrl, out var uri) || uri is null)
        {
            throw new ArgumentException("Feed URL must be a valid http:// or https:// address.", nameof(feedUrl));
        }

        var custom = NewsSettingsStorage.ReadCustomFeeds(
            Preferences.Default.Get<string?>(NewsSettingsStorage.CustomFeedsKey, null),
            _logger);

        var created = new NewsSource(
            $"custom-{Guid.NewGuid():N}",
            trimmedName,
            uri.AbsoluteUri,
            NewsCountry.Custom,
            IsPreconfigured: false,
            IsEnabled: true,
            AttributionText: trimmedName);
        custom.Add(created);

        Preferences.Default.Set(NewsSettingsStorage.CustomFeedsKey, NewsSettingsStorage.WriteCustomFeeds(custom));
        Changed?.Invoke(this, EventArgs.Empty);
        return created;
    }

    /// <inheritdoc />
    public bool RemoveCustomFeed(string sourceId)
    {
        var custom = NewsSettingsStorage.ReadCustomFeeds(
            Preferences.Default.Get<string?>(NewsSettingsStorage.CustomFeedsKey, null),
            _logger);
        var removed = custom.RemoveAll(f => string.Equals(f.Id, sourceId, StringComparison.Ordinal)) > 0;
        if (!removed)
        {
            return false;
        }

        Preferences.Default.Set(NewsSettingsStorage.CustomFeedsKey, NewsSettingsStorage.WriteCustomFeeds(custom));
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }
}
