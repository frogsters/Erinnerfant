using System.ComponentModel;
using Erinnerfant.Services.News;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Views;

/// <summary>
/// Full-screen built-in article and news-site view with optional feed preview image, adjustable WebView text zoom,
/// and domain-restricted navigation (issue #123).
/// </summary>
public partial class NewsArticlePage : ContentPage
{
    private static readonly HttpClient ImageProbeClient = new() { Timeout = TimeSpan.FromSeconds(8) };

    private readonly NewsArticleViewModel _viewModel;
    private readonly ILogger<NewsArticlePage> _logger;
    private CancellationTokenSource? _imageCheckCts;
    private Uri? _loadedUrl;

    /// <summary>
    /// Initializes a new instance of the <see cref="NewsArticlePage"/> class.
    /// </summary>
    public NewsArticlePage(NewsArticleViewModel viewModel, ILogger<NewsArticlePage> logger)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _logger = logger;
        BindingContext = viewModel;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        ArticleWebView.HandlerChanged += OnWebViewHandlerChanged;
    }

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadCurrentUrlIfNeeded();
        ApplyAndroidWebViewSettings();
        StartPreviewImageCheck();
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        CancelImageCheck();
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        if (ArticleWebView.CanGoBack)
        {
            ArticleWebView.GoBack();
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (ArticleWebView.CanGoBack)
        {
            ArticleWebView.GoBack();
            return;
        }

        await _viewModel.CloseCommand.ExecuteAsync(null);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(NewsArticleViewModel.CurrentUrl))
        {
            LoadCurrentUrlIfNeeded();
        }
        else if (e.PropertyName is nameof(NewsArticleViewModel.ReloadVersion))
        {
            ReloadCurrentUrl();
        }
        else if (e.PropertyName is nameof(NewsArticleViewModel.TextZoomPercent))
        {
            ApplyAndroidWebViewSettings();
        }
        else if (e.PropertyName is nameof(NewsArticleViewModel.PreviewImageUrl))
        {
            StartPreviewImageCheck();
        }
    }

    private void OnWebViewHandlerChanged(object? sender, EventArgs e)
    {
        ApplyAndroidWebViewSettings();
    }

    private void LoadCurrentUrlIfNeeded()
    {
        if (_viewModel.CurrentUrl is null || _viewModel.CurrentUrl == _loadedUrl)
        {
            return;
        }

        _loadedUrl = _viewModel.CurrentUrl;
        ArticleWebView.Source = new UrlWebViewSource { Url = _loadedUrl.AbsoluteUri };
    }

    private void ReloadCurrentUrl()
    {
        if (_viewModel.CurrentUrl is null)
        {
            return;
        }

        _loadedUrl = _viewModel.CurrentUrl;
        ArticleWebView.Source = new UrlWebViewSource { Url = _loadedUrl.AbsoluteUri };
    }

    private void OnWebViewNavigating(object? sender, WebNavigatingEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(e.Url) || string.Equals(e.Url, "about:blank", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (!Uri.TryCreate(e.Url, UriKind.Absolute, out var targetUri))
        {
            e.Cancel = true;
            return;
        }

        var decision = _viewModel.EvaluateNavigation(targetUri);
        if (decision == NewsWebNavigationDecision.AllowInWebView)
        {
            _viewModel.OnNavigationStarted();
            return;
        }

        e.Cancel = true;
        if (decision == NewsWebNavigationDecision.OpenExternally)
        {
            _ = _viewModel.OpenExternalLinkCommand.ExecuteAsync(targetUri);
        }
    }

    private void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
    {
        var succeeded = e.Result == WebNavigationResult.Success;
        if (!succeeded && e.Result != WebNavigationResult.Cancel)
        {
            _logger.LogWarning("News article WebView navigation failed ({Result}) for {Url}", e.Result, e.Url);
            _viewModel.OnNavigationCompleted(succeeded: false);
            return;
        }

        _viewModel.OnNavigationCompleted(succeeded: true);
        ApplyAndroidWebViewSettings();
    }

    private void StartPreviewImageCheck()
    {
        CancelImageCheck();
        var imageUri = _viewModel.PreviewImageUrl;
        if (imageUri is null)
        {
            return;
        }

        var cts = new CancellationTokenSource();
        _imageCheckCts = cts;
        _ = VerifyPreviewImageAsync(imageUri, cts.Token);
    }

    private async Task VerifyPreviewImageAsync(Uri imageUri, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, imageUri);
            request.Headers.UserAgent.ParseAdd("Erinnerfant/1.0");
            using var response = await ImageProbeClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            var mediaType = response.Content.Headers.ContentType?.MediaType;
            var isImage = response.IsSuccessStatusCode
                && (string.IsNullOrEmpty(mediaType)
                    || mediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase));

            if (!isImage && !cancellationToken.IsCancellationRequested)
            {
                MainThread.BeginInvokeOnMainThread(_viewModel.OnPreviewImageLoadFailed);
            }
        }
        catch (OperationCanceledException)
        {
            // View disappeared or image URL changed.
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Preview image check failed for {ImageUri}; collapsing preview area", imageUri);
            if (!cancellationToken.IsCancellationRequested)
            {
                MainThread.BeginInvokeOnMainThread(_viewModel.OnPreviewImageLoadFailed);
            }
        }
    }

    private void CancelImageCheck()
    {
        if (_imageCheckCts is null)
        {
            return;
        }

        _imageCheckCts.Cancel();
        _imageCheckCts.Dispose();
        _imageCheckCts = null;
    }

    private void ApplyAndroidWebViewSettings()
    {
#if ANDROID
        if (ArticleWebView.Handler?.PlatformView is Android.Webkit.WebView nativeWebView)
        {
            nativeWebView.Settings.JavaScriptEnabled = true;
            nativeWebView.Settings.DomStorageEnabled = true;
            nativeWebView.Settings.BuiltInZoomControls = true;
            nativeWebView.Settings.DisplayZoomControls = false;
            nativeWebView.Settings.LoadWithOverviewMode = true;
            nativeWebView.Settings.UseWideViewPort = true;
            nativeWebView.Settings.TextZoom = _viewModel.TextZoomPercent;
        }
#endif
    }
}
