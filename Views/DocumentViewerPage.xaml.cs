using System.ComponentModel;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging;
#if ANDROID
using Android.Webkit;
#endif

namespace Erinnerfant.Views;

/// <summary>
/// In-app page that shows a public web document such as the privacy policy in a WebView, restricted to the document's
/// own host, so opening it never leaves Erinnerfant or interrupts a pinned kiosk mode (issue #145).
/// </summary>
public partial class DocumentViewerPage : ContentPage
{
    private readonly DocumentViewerViewModel _viewModel;
    private readonly ILogger<DocumentViewerPage> _logger;
    private Uri? _loadedUrl;

    /// <summary>Initializes a new instance of the <see cref="DocumentViewerPage"/> class.</summary>
    public DocumentViewerPage(DocumentViewerViewModel viewModel, ILogger<DocumentViewerPage> logger)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _logger = logger;
        BindingContext = viewModel;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        DocumentWebView.HandlerChanged += (_, _) => ApplyAndroidWebViewSettings();
    }

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadCurrentUrlIfNeeded();
        ApplyAndroidWebViewSettings();
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        if (DocumentWebView.CanGoBack)
        {
            DocumentWebView.GoBack();
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private void OnBackTapped(object? sender, TappedEventArgs e) => GoBackOrClose();

    private void OnBackClicked(object? sender, EventArgs e) => GoBackOrClose();

    private void GoBackOrClose()
    {
        if (DocumentWebView.CanGoBack && _viewModel.ShowWebView)
        {
            DocumentWebView.GoBack();
            return;
        }

        _ = _viewModel.CloseCommand.ExecuteAsync(null);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(DocumentViewerViewModel.DocumentUrl))
        {
            LoadCurrentUrlIfNeeded();
        }
        else if (e.PropertyName is nameof(DocumentViewerViewModel.ReloadVersion))
        {
            ReloadCurrentUrl();
        }
    }

    private void LoadCurrentUrlIfNeeded()
    {
        if (_viewModel.DocumentUrl is null || _viewModel.DocumentUrl == _loadedUrl || !_viewModel.ShowWebView)
        {
            return;
        }

        _loadedUrl = _viewModel.DocumentUrl;
        DocumentWebView.Source = new UrlWebViewSource { Url = _loadedUrl.AbsoluteUri };
    }

    private void ReloadCurrentUrl()
    {
        if (_viewModel.DocumentUrl is null || !_viewModel.ShowWebView)
        {
            return;
        }

        _loadedUrl = _viewModel.DocumentUrl;
        DocumentWebView.Source = new UrlWebViewSource { Url = _loadedUrl.AbsoluteUri };
    }

    private void OnWebViewNavigating(object? sender, WebNavigatingEventArgs e)
    {
        if (!_viewModel.ShouldAllowNavigation(e.Url))
        {
            e.Cancel = true;
            return;
        }

        if (!string.Equals(e.Url, "about:blank", StringComparison.OrdinalIgnoreCase))
        {
            _viewModel.OnNavigationStarted();
        }
    }

    private void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
    {
        if (e.Result == WebNavigationResult.Cancel)
        {
            return;
        }

        var succeeded = e.Result == WebNavigationResult.Success;
        if (!succeeded)
        {
            _logger.LogWarning("Document WebView navigation failed ({Result}) for {Url}", e.Result, e.Url);
        }

        _viewModel.OnNavigationCompleted(succeeded);
        ApplyAndroidWebViewSettings();
    }

    private void ApplyAndroidWebViewSettings()
    {
#if ANDROID
        if (DocumentWebView.Handler?.PlatformView is Android.Webkit.WebView nativeWebView)
        {
            nativeWebView.Settings.JavaScriptEnabled = true;
            nativeWebView.Settings.DomStorageEnabled = true;
            nativeWebView.Settings.BuiltInZoomControls = true;
            nativeWebView.Settings.DisplayZoomControls = false;
            nativeWebView.Settings.SetSupportMultipleWindows(false);
            nativeWebView.Settings.JavaScriptCanOpenWindowsAutomatically = false;
            nativeWebView.SetDownloadListener(BlockedDownloadListener.Instance);
        }
#endif
    }

#if ANDROID
    /// <summary>Ignores downloads, which would otherwise hand the file to another app.</summary>
    private sealed class BlockedDownloadListener : Java.Lang.Object, IDownloadListener
    {
        public static BlockedDownloadListener Instance { get; } = new();

        public void OnDownloadStart(string? url, string? userAgent, string? contentDisposition, string? mimetype, long contentLength)
        {
        }
    }
#endif
}
