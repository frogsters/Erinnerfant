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
/// View model of the user-facing news page showing articles from all enabled DACH and custom RSS feeds (issue #120).
/// </summary>
public partial class NewsViewModel : ViewModelBase
{
    private readonly INewsSettingsService _newsSettings;
    private readonly INewsService _newsService;
    private readonly IWebLinkLauncher _webLinks;

    [ObservableProperty]
    private bool showsNoSourcesEnabled;

    [ObservableProperty]
    private bool showsNoArticles;

    [ObservableProperty]
    private bool hasArticles;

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

    /// <summary>Gets the loaded articles sorted newest first.</summary>
    public ObservableCollection<NewsArticleItemViewModel> Articles { get; } = new();

    /// <summary>Gets a value indicating whether a non-fatal status warning (e.g. one unreachable feed) is shown.</summary>
    public bool HasStatusMessage => !string.IsNullOrEmpty(StatusMessage);

    /// <summary>Loads articles from all currently enabled news sources.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        StatusMessage = null;
        Articles.Clear();

        var enabled = _newsSettings.GetEnabledSources();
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
            Articles.Add(new NewsArticleItemViewModel(article, OpenArticleAsync));
        }

        HasArticles = Articles.Count > 0;
        ShowsNoArticles = !HasArticles;
        if (result.FailedSourceNames.Count > 0)
        {
            StatusMessage = string.Format(
                CultureInfo.CurrentCulture,
                AppResources.NewsPartialLoadWarningFormat,
                string.Join(", ", result.FailedSourceNames));
        }
    });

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
