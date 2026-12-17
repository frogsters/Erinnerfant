using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.News;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Row model for a single article on <see cref="NewsViewModel"/> with source attribution and direct link (issues #120, #123).
/// </summary>
public sealed partial class NewsArticleItemViewModel : ObservableObject
{
    private readonly Func<NewsArticle, Task> _openArticle;
    private readonly NewsArticle _article;

    /// <summary>
    /// Initializes a new instance of the <see cref="NewsArticleItemViewModel"/> class.
    /// </summary>
    public NewsArticleItemViewModel(NewsArticle article, Func<NewsArticle, Task> openArticle)
    {
        ArgumentNullException.ThrowIfNull(article);
        _article = article;
        Title = article.Title;
        Subtitle = article.Subtitle;
        AttributionText = article.AttributionText;
        SourceId = article.SourceId;
        Link = article.Link;
        ImageUrl = article.ImageUrl;
        PublishedText = article.PublishedAt.HasValue
            ? article.PublishedAt.Value.ToLocalTime().ToString("dd.MM.yyyy, HH:mm", CultureInfo.GetCultureInfo("de-AT"))
            : string.Empty;
        MetaLine = string.IsNullOrEmpty(PublishedText)
            ? AttributionText
            : $"{AttributionText} • {PublishedText}";
        AccessibleName = $"{Title}. {MetaLine}";
        _openArticle = openArticle;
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

    /// <summary>Gets the optional preview image URL extracted from the feed (issue #123).</summary>
    public Uri? ImageUrl { get; }

    /// <summary>Gets the screen-reader description.</summary>
    public string AccessibleName { get; }

    /// <summary>Opens the article in the built-in article view (issue #123).</summary>
    [RelayCommand]
    private Task OpenAsync() => _openArticle(_article);
}

/// <summary>
/// Large tile for an enabled news source opening its homepage in the built-in article view (issue #123).
/// </summary>
public sealed partial class NewsSourceTileViewModel : ObservableObject
{
    private readonly Func<NewsSourceTileViewModel, Task> _openSite;

    /// <summary>
    /// Initializes a new instance of the <see cref="NewsSourceTileViewModel"/> class.
    /// </summary>
    public NewsSourceTileViewModel(
        string sourceId,
        string name,
        Uri homepageUri,
        Func<NewsSourceTileViewModel, Task> openSite)
    {
        SourceId = sourceId;
        Name = name;
        HomepageUri = homepageUri;
        AccessibleName = $"{name}. {AppResources.NewsSiteTileSubtitle}";
        _openSite = openSite;
    }

    /// <summary>Gets the source identifier.</summary>
    public string SourceId { get; }

    /// <summary>Gets the human-readable source name.</summary>
    public string Name { get; }

    /// <summary>Gets the homepage URI opened in the built-in view.</summary>
    public Uri HomepageUri { get; }

    /// <summary>Gets the screen-reader description.</summary>
    public string AccessibleName { get; }

    /// <summary>Opens the news site homepage in the built-in article view.</summary>
    [RelayCommand]
    private Task OpenAsync() => _openSite(this);
}

/// <summary>
/// One two-column row of <see cref="NewsSourceTileViewModel"/> tiles for <c>NewsPage</c> (issue #123),
/// avoiding <c>FlexLayout</c> and <c>BindingContext</c>+<c>IsVisible</c> on Grid children.
/// </summary>
public sealed class NewsSourceTileRowViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NewsSourceTileRowViewModel"/> class.
    /// </summary>
    public NewsSourceTileRowViewModel(NewsSourceTileViewModel first, NewsSourceTileViewModel? second)
    {
        First = first;
        Second = second;
    }

    /// <summary>Gets the left tile of the row.</summary>
    public NewsSourceTileViewModel First { get; }

    /// <summary>Gets the optional right tile of the row.</summary>
    public NewsSourceTileViewModel? Second { get; }

    /// <summary>Gets a value indicating whether the right tile is present.</summary>
    public bool HasSecond => Second is not null;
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
/// View model of the user-facing news page showing site tiles (issue #123) and articles from all enabled DACH and
/// custom RSS feeds (issue #120), with in-memory source filter chips (issue #122).
/// </summary>
public partial class NewsViewModel : ViewModelBase
{
    private readonly INewsSettingsService _newsSettings;
    private readonly INewsService _newsService;
    private readonly INavigationService _navigation;
    private readonly List<NewsArticleItemViewModel> _loadedArticles = [];
    private readonly Dictionary<string, string> _allowedDomainsBySourceId = new(StringComparer.Ordinal);
    private string? _selectedSourceId;

    [ObservableProperty]
    private bool showsNoSourcesEnabled;

    [ObservableProperty]
    private bool showsNoArticles;

    [ObservableProperty]
    private bool hasArticles;

    [ObservableProperty]
    private bool hasSourceTiles;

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
        INavigationService navigation,
        ILogger<NewsViewModel> logger)
        : base(logger)
    {
        _newsSettings = newsSettings;
        _newsService = newsService;
        _navigation = navigation;
    }

    /// <summary>Gets the visible articles (newest first), narrowed to the selected source chip.</summary>
    public ObservableCollection<NewsArticleItemViewModel> Articles { get; } = new();

    /// <summary>Gets the site tiles for all currently enabled news sources (issue #123).</summary>
    public ObservableCollection<NewsSourceTileViewModel> SourceTiles { get; } = new();

    /// <summary>Gets the two-column rows of site tiles rendered on <c>NewsPage</c> (issue #123).</summary>
    public ObservableCollection<NewsSourceTileRowViewModel> SourceTileRows { get; } = new();

    /// <summary>Gets the source filter chips: "Alle" plus one per enabled source; empty when fewer than two sources are enabled.</summary>
    public ObservableCollection<NewsFilterChipViewModel> FilterChips { get; } = new();

    /// <summary>Gets the identifier of the source currently filtered, or <see langword="null"/> for "Alle".</summary>
    public string? SelectedSourceId => _selectedSourceId;

    /// <summary>Gets a value indicating whether a non-fatal status warning (e.g. one unreachable feed) is shown.</summary>
    public bool HasStatusMessage => !string.IsNullOrEmpty(StatusMessage);

    /// <summary>Loads site tiles and articles from all currently enabled news sources.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        StatusMessage = null;
        Articles.Clear();
        _loadedArticles.Clear();
        ShowsNoArticlesForFilter = false;

        var enabled = _newsSettings.GetEnabledSources();
        RebuildSourceTiles(enabled);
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

    private void RebuildSourceTiles(IReadOnlyList<NewsSource> enabled)
    {
        SourceTiles.Clear();
        SourceTileRows.Clear();
        _allowedDomainsBySourceId.Clear();

        foreach (var source in enabled)
        {
            if (NewsSourceCatalog.TryResolveHomepageUri(source, out var homepageUri) && homepageUri is not null)
            {
                _allowedDomainsBySourceId[source.Id] = NewsDomainPolicy.GetAllowedDomain(homepageUri);
                SourceTiles.Add(new NewsSourceTileViewModel(source.Id, source.Name, homepageUri, OpenSiteTileAsync));
            }
        }

        for (var i = 0; i < SourceTiles.Count; i += 2)
        {
            var second = i + 1 < SourceTiles.Count ? SourceTiles[i + 1] : null;
            SourceTileRows.Add(new NewsSourceTileRowViewModel(SourceTiles[i], second));
        }

        HasSourceTiles = SourceTiles.Count > 0;
    }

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
            OnPropertyChanged(nameof(SelectedSourceId));
        }

        FilterChips.Clear();
        var specs = NewsSourceFilter.BuildChips(enabled, AppResources.NewsFilterAll);
        foreach (var spec in specs)
        {
            var chip = new NewsFilterChipViewModel(spec.SourceId, spec.Label, SelectFilterAsync)
            {
                IsSelected = string.Equals(spec.SourceId, _selectedSourceId, StringComparison.Ordinal)
            };
            FilterChips.Add(chip);
        }

        ShowsFilterChips = FilterChips.Count > 0;
    }

    private Task SelectFilterAsync(string? sourceId)
    {
        if (string.Equals(_selectedSourceId, sourceId, StringComparison.Ordinal))
        {
            return Task.CompletedTask;
        }

        _selectedSourceId = sourceId;
        OnPropertyChanged(nameof(SelectedSourceId));

        foreach (var chip in FilterChips)
        {
            chip.IsSelected = string.Equals(chip.SourceId, _selectedSourceId, StringComparison.Ordinal);
        }

        ApplyFilter();
        return Task.CompletedTask;
    }

    private void ApplyFilter()
    {
        Articles.Clear();
        var visible = NewsSourceFilter.Apply(_loadedArticles, static a => a.SourceId, _selectedSourceId);
        foreach (var item in visible)
        {
            Articles.Add(item);
        }

        HasArticles = Articles.Count > 0;
        ShowsNoArticles = _loadedArticles.Count == 0;
        ShowsNoArticlesForFilter = _loadedArticles.Count > 0 && Articles.Count == 0;
    }

    private Task OpenArticleAsync(NewsArticle article)
    {
        _allowedDomainsBySourceId.TryGetValue(article.SourceId, out var allowedDomain);
        var parameters = NewsArticleNavigation.BuildParameters(
            article.Link,
            article.Title,
            article.SourceName,
            article.ImageUrl,
            allowedDomain);

        return _navigation.PushAsync(Routes.NewsArticle, parameters);
    }

    private Task OpenSiteTileAsync(NewsSourceTileViewModel tile)
    {
        var parameters = NewsArticleNavigation.BuildParameters(
            tile.HomepageUri,
            tile.Name,
            tile.Name,
            imageUrl: null,
            allowedDomain: NewsDomainPolicy.GetAllowedDomain(tile.HomepageUri));

        return _navigation.PushAsync(Routes.NewsArticle, parameters);
    }
}
