using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Apps;
using Erinnerfant.Services.Home;
using Erinnerfant.Services.Links;
using Erinnerfant.Services.News;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the built-in, senior-friendly news article and site view (issue #123):
/// manages the target URL, optional feed preview image (collapsing cleanly when absent or failing),
/// WebView text zoom tied to the app's text scale, loading/error state, and domain restriction.
/// </summary>
public sealed partial class NewsArticleViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private readonly IHomeNavigationService _homeNavigation;
    private readonly IWebLinkLauncher _webLinks;
    private readonly IExternalAppPolicy _externalApps;

    [ObservableProperty]
    private string title = string.Empty;

    [ObservableProperty]
    private string sourceName = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWebView))]
    private Uri? currentUrl;

    [ObservableProperty]
    private string allowedDomain = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowPreviewImage))]
    private Uri? previewImageUrl;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowPreviewImage))]
    private bool hasPreviewImageLoadFailed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanDecreaseTextSize))]
    [NotifyPropertyChangedFor(nameof(CanIncreaseTextSize))]
    private int textZoomPercent;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWebView))]
    private bool hasLoadError;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNavigationNotice))]
    private string? navigationNotice;

    [ObservableProperty]
    private int reloadVersion;

    /// <summary>
    /// Initializes a new instance of the <see cref="NewsArticleViewModel"/> class.
    /// </summary>
    public NewsArticleViewModel(
        INavigationService navigation,
        IHomeNavigationService homeNavigation,
        IWebLinkLauncher webLinks,
        IExternalAppPolicy externalApps,
        ISettingsService settings,
        ILogger<NewsArticleViewModel> logger)
        : base(logger)
    {
        _navigation = navigation;
        _homeNavigation = homeNavigation;
        _webLinks = webLinks;
        _externalApps = externalApps;
        TextZoomPercent = NewsArticleTextZoom.FromTextScale(settings.Current.TextScale);
    }

    /// <summary>Gets a value indicating whether the feed preview image should be rendered above the WebView.</summary>
    public bool ShowPreviewImage => PreviewImageUrl is not null && !HasPreviewImageLoadFailed;

    /// <summary>Gets a value indicating whether the WebView itself is visible.</summary>
    public bool ShowWebView => CurrentUrl is not null && !HasLoadError;

    /// <summary>Gets a value indicating whether the text zoom can be decreased further.</summary>
    public bool CanDecreaseTextSize => TextZoomPercent > NewsArticleTextZoom.MinZoomPercent;

    /// <summary>Gets a value indicating whether the text zoom can be increased further.</summary>
    public bool CanIncreaseTextSize => TextZoomPercent < NewsArticleTextZoom.MaxZoomPercent;

    /// <summary>Gets a value indicating whether a non-fatal navigation notice (e.g. blocked external link in kiosk mode) is visible.</summary>
    public bool HasNavigationNotice => !string.IsNullOrEmpty(NavigationNotice);

    /// <summary>
    /// Configures the view model with the target article or news-site homepage URL and optional feed preview image.
    /// </summary>
    public void Initialize(
        Uri url,
        string? title,
        string? sourceName,
        Uri? previewImageUrl = null,
        string? allowedDomain = null)
    {
        ArgumentNullException.ThrowIfNull(url);

        if (!NewsFeedUrlValidator.TryNormalizeHttpUri(url.AbsoluteUri, out var normalizedUrl) || normalizedUrl is null)
        {
            HasLoadError = true;
            IsLoading = false;
            return;
        }

        Uri? normalizedImage = null;
        if (previewImageUrl is not null
            && NewsFeedUrlValidator.TryNormalizeHttpUri(previewImageUrl.AbsoluteUri, out var parsedImage))
        {
            normalizedImage = parsedImage;
        }

        Title = title?.Trim() ?? string.Empty;
        SourceName = sourceName?.Trim() ?? string.Empty;
        AllowedDomain = string.IsNullOrWhiteSpace(allowedDomain)
            ? NewsDomainPolicy.GetAllowedDomain(normalizedUrl)
            : allowedDomain.Trim().TrimEnd('.').ToLowerInvariant();
        PreviewImageUrl = normalizedImage;
        HasPreviewImageLoadFailed = false;
        HasLoadError = false;
        NavigationNotice = null;
        IsLoading = true;
        CurrentUrl = normalizedUrl;
    }

    /// <summary>
    /// Evaluates a WebView navigation request against the source's allowed domain and kiosk policy.
    /// </summary>
    public NewsWebNavigationDecision EvaluateNavigation(Uri? targetUri)
    {
        var decision = NewsDomainPolicy.EvaluateNavigation(
            targetUri,
            AllowedDomain,
            _externalApps.AreExternalAppsAllowed);

        if (decision == NewsWebNavigationDecision.AllowInWebView)
        {
            NavigationNotice = null;
        }
        else if (decision == NewsWebNavigationDecision.Block
            && targetUri is not null
            && (targetUri.Scheme == Uri.UriSchemeHttps || targetUri.Scheme == Uri.UriSchemeHttp)
            && !_externalApps.AreExternalAppsAllowed)
        {
            NavigationNotice = AppResources.NewsArticleExternalLinkBlocked;
        }

        return decision;
    }

    /// <summary>Opens an external cross-domain link in the system browser when allowed.</summary>
    [RelayCommand]
    private async Task OpenExternalLinkAsync(Uri? uri)
    {
        if (uri is null || !_externalApps.AreExternalAppsAllowed)
        {
            return;
        }

        await _webLinks.OpenAsync(uri);
    }

    /// <summary>Marks the start of a WebView page load.</summary>
    public void OnNavigationStarted()
    {
        HasLoadError = false;
        IsLoading = true;
    }

    /// <summary>Marks the completion of a WebView page load.</summary>
    public void OnNavigationCompleted(bool succeeded)
    {
        IsLoading = false;
        HasLoadError = !succeeded;
    }

    /// <summary>Collapses the preview image area cleanly when the remote image fails to load.</summary>
    public void OnPreviewImageLoadFailed()
    {
        HasPreviewImageLoadFailed = true;
    }

    /// <summary>Decreases the WebView text zoom by one step.</summary>
    [RelayCommand]
    private void DecreaseTextSize()
    {
        TextZoomPercent = NewsArticleTextZoom.StepDown(TextZoomPercent);
    }

    /// <summary>Increases the WebView text zoom by one step.</summary>
    [RelayCommand]
    private void IncreaseTextSize()
    {
        TextZoomPercent = NewsArticleTextZoom.StepUp(TextZoomPercent);
    }

    /// <summary>Retries loading the current URL after an error.</summary>
    [RelayCommand]
    private void Retry()
    {
        if (CurrentUrl is null)
        {
            return;
        }

        HasLoadError = false;
        NavigationNotice = null;
        IsLoading = true;
        ReloadVersion++;
    }

    /// <summary>Closes the article view and returns to the news list.</summary>
    [RelayCommand]
    private Task CloseAsync() => _navigation.GoBackAsync();

    /// <summary>Returns directly to the Erinnerfant start page.</summary>
    [RelayCommand]
    private Task GoHomeAsync() => _homeNavigation.GoHomeAsync();
}
