using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Links;
using Erinnerfant.Services.News;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Row model for a single article on <see cref="NewsViewModel"/> with source attribution and direct link (issue #120).
/// </summary>
public sealed partial class NewsArticleItemViewModel : ObservableObject
{
    private readonly Func<Uri, Task> _openLink;

    /// <summary>
    /// Initializes a new instance of the <see cref="NewsArticleItemViewModel"/> class.
    /// </summary>
    public NewsArticleItemViewModel(NewsArticle article, Func<Uri, Task> openLink)
    {
        ArgumentNullException.ThrowIfNull(article);
        Title = article.Title;
        Subtitle = article.Subtitle;
        AttributionText = article.AttributionText;
        SourceId = article.SourceId;
        Link = article.Link;
        PublishedText = article.PublishedAt.HasValue
            ? article.PublishedAt.Value.ToLocalTime().ToString("dd.MM.yyyy, HH:mm", CultureInfo.GetCultureInfo("de-AT"))
            : string.Empty;
        MetaLine = string.IsNullOrEmpty(PublishedText)
            ? AttributionText
            : $"{AttributionText} • {PublishedText}";
        AccessibleName = $"{Title}. {MetaLine}";
        _openLink = openLink;
    }

    /// <summary>Gets the original article headline, unchanged.</summary>
    public string Title { get; }

    /// <summary>Gets the plain-text subtitle or teaser.</summary>
    public string Subtitle { get; }

    /// <summary>Gets a value indicating whether a subtitle is present.</summary>
    public bool HasSubtitle => !string.IsNullOrEmpty(Subtitle);

    /// <summary>Gets the identifier of the source this article came from (used by the source filter, issue #122).</summary>
    public string SourceId { get; }

    /// <summary>Gets the source attribution text (e.g. "Artikel von derStandard.at").</summary>
    public string AttributionText { get; }

    /// <summary>Gets the formatted local publication date/time, or empty if unknown.</summary>
    public string PublishedText { get; }

    /// <summary>Gets the combined attribution and publication date line.</summary>
    public string MetaLine { get; }

    /// <summary>Gets the direct original article URL without any redirect.</summary>
    public Uri Link { get; }

    /// <summary>Gets the screen-reader description.</summary>
    public string AccessibleName { get; }

    /// <summary>Opens the original article URL directly in the browser.</summary>
    [RelayCommand]
    private Task OpenAsync() => _openLink(Link);
}

/// <summary>
/// One source filter chip on the news page, e.g. "Alle" or "derStandard.at", styled like the diary filter chips (issue #122).
/// </summary>
public sealed partial class NewsFilterChipViewModel : ObservableObject
{
    private readonly Func<string?, Task> _select;

    [ObservableProperty]
    private bool isSelected;

    /// <summary>
    /// Initializes a new instance of the <see cref="NewsFilterChipViewModel"/> class.
    /// </summary>
    public NewsFilterChipViewModel(string? sourceId, string label, Func<string?, Task> select)
    {
        SourceId = sourceId;
        Label = label;
        _select = select;
    }

    /// <summary>Gets the filtered source identifier, or <see langword="null"/> for "Alle".</summary>
    public string? SourceId { get; }

    /// <summary>Gets the chip label.</summary>
    public string Label { get; }

    /// <summary>Shows only the articles of this chip's source.</summary>
    [RelayCommand]
    private Task SelectAsync() => _select(SourceId);
}

/// <summary>
/// View model of the user-facing news page showing articles from all enabled DACH and custom RSS feeds (issue #120),
/// with in-memory source filter chips (issue #122).
/// </summary>
public partial class NewsViewModel : ViewModelBase
{
    private readonly INewsSettingsService _newsSettings;
    private readonly INewsService _newsService;
    private readonly IWebLinkLauncher _webLinks;
    private readonly List<NewsArticleItemViewModel> _loadedArticles = [];
    private string? _selectedSourceId;

    [ObservableProperty]
    private bool showsNoSourcesEnabled;

    [ObservableProperty]
    private bool showsNoArticles;

    [ObservableProperty]
    private bool hasArticles;

    [ObservableProperty]
    private bool showsFilterChips;

    [ObservableProperty]
    private bool showsNoArticlesForFilter;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusMessage))]
    private string? statusMessage;

    /// <summary>
    /// Initializes a new instance of the <see cref="NewsViewModel"/> class.
    /// </summary>
    public NewsViewModel(
        INewsSettingsService newsSettings,
        INewsService newsService,
        IWebLinkLauncher webLinks,
        ILogger<NewsViewModel> logger)
        : base(logger)
    {
        _newsSettings = newsSettings;
        _newsService = newsService;
        _webLinks = webLinks;
    }

    /// <summary>Gets the visible articles (newest first), narrowed to the selected source chip.</summary>
    public ObservableCollection<NewsArticleItemViewModel> Articles { get; } = new();

    /// <summary>Gets the source filter chips: "Alle" plus one per enabled source; empty when fewer than two sources are enabled.</summary>
    public ObservableCollection<NewsFilterChipViewModel> FilterChips { get; } = new();

    /// <summary>Gets the identifier of the source currently filtered, or <see langword="null"/> for "Alle".</summary>
    public string? SelectedSourceId => _selectedSourceId;

    /// <summary>Gets a value indicating whether a non-fatal status warning (e.g. one unreachable feed) is shown.</summary>
    public bool HasStatusMessage => !string.IsNullOrEmpty(StatusMessage);

    /// <summary>Loads articles from all currently enabled news sources.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        StatusMessage = null;
        Articles.Clear();
        _loadedArticles.Clear();
        ShowsNoArticlesForFilter = false;

        var enabled = _newsSettings.GetEnabledSources();
        RebuildFilterChips(enabled);
        if (enabled.Count == 0)
        {
            ShowsNoSourcesEnabled = true;
            ShowsNoArticles = false;
            HasArticles = false;
            return;
        }

        ShowsNoSourcesEnabled = false;
        var result = await _newsService.LoadArticlesAsync();
        foreach (var article in result.Articles)
        {
            _loadedArticles.Add(new NewsArticleItemViewModel(article, OpenArticleAsync));
        }

        ApplyFilter();
        if (result.FailedSourceNames.Count > 0)
        {
            StatusMessage = string.Format(
                CultureInfo.CurrentCulture,
                AppResources.NewsPartialLoadWarningFormat,
                string.Join(", ", result.FailedSourceNames));
        }
    });

    /// <summary>
    /// Rebuilds the chip row from the enabled sources and falls back to "Alle" when the selected source
    /// is no longer enabled or the chip row is hidden.
    /// </summary>
    private void RebuildFilterChips(IReadOnlyList<NewsSource> enabled)
    {
        var previous = _selectedSourceId;
        _selectedSourceId = NewsSourceFilter.ResolveSelection(_selectedSourceId, enabled);
        if (previous is not null && _selectedSourceId is null)
        {
            Logger.LogInformation("News source filter {SourceId} is no longer available; falling back to all sources", previous);
        }

        FilterChips.Clear();
        foreach (var chip in NewsSourceFilter.BuildChips(enabled, AppResources.NewsFilterAll))
        {
            FilterChips.Add(new NewsFilterChipViewModel(chip.SourceId, chip.Label, SelectSourceAsync)
            {
                IsSelected = string.Equals(chip.SourceId, _selectedSourceId, StringComparison.Ordinal)
            });
        }

        ShowsFilterChips = FilterChips.Count > 0;
    }

    /// <summary>Selects a source chip (or "Alle" for <see langword="null"/>) and filters the already loaded articles in memory.</summary>
    private Task SelectSourceAsync(string? sourceId)
    {
        _selectedSourceId = sourceId;
        foreach (var chip in FilterChips)
        {
            chip.IsSelected = string.Equals(chip.SourceId, sourceId, StringComparison.Ordinal);
        }

        Logger.LogDebug("News source filter changed to {SourceId}", sourceId ?? "all");
        ApplyFilter();
        return Task.CompletedTask;
    }

    /// <summary>Refreshes the visible article list and empty states from the loaded articles and the selected chip.</summary>
    private void ApplyFilter()
    {
        Articles.Clear();
        foreach (var article in NewsSourceFilter.Apply(_loadedArticles, a => a.SourceId, _selectedSourceId))
        {
            Articles.Add(article);
        }

        HasArticles = Articles.Count > 0;
        ShowsNoArticlesForFilter = !HasArticles && _selectedSourceId is not null && _loadedArticles.Count > 0;
        ShowsNoArticles = !HasArticles && !ShowsNoArticlesForFilter;
    }

    private async Task OpenArticleAsync(Uri link)
    {
        ErrorMessage = null;
        var opened = await _webLinks.OpenAsync(link);
        if (!opened)
        {
            ErrorMessage = AppResources.NewsOpenArticleFailed;
        }
    }
}
