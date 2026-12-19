using System.Text.Json;
using Erinnerfant.Services.HomeWidgets;
using Erinnerfant.ViewModels.HomeWidgets;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Views;

/// <summary>
/// Minimal in-app WebView page for URL shortcuts when pinned kiosk mode blocks external browsers (issues #160, #161).
/// </summary>
public partial class WebShortcutPage : ContentPage, IQueryAttributable
{
    private readonly WebShortcutViewModel _viewModel;
    private readonly ILogger<WebShortcutPage> _logger;
    private Uri? _loadedUrl;

    /// <summary>Initializes a new instance of the <see cref="WebShortcutPage"/> class.</summary>
    public WebShortcutPage(WebShortcutViewModel viewModel, ILogger<WebShortcutPage> logger)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _logger = logger;
        BindingContext = viewModel;
        _viewModel.ReloadRequested += OnReloadRequested;
        ShortcutWebView.HandlerChanged += (_, _) => ApplyAndroidWebViewSettings();
    }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        var rawUrl = query.TryGetValue(ShortcutLauncher.UrlParameter, out var u) ? u?.ToString() : null;
        var pageTitle = query.TryGetValue(ShortcutLauncher.TitleParameter, out var t) ? t?.ToString() : null;
        _viewModel.ApplyParameters(rawUrl, pageTitle);
        LoadIfNeeded();
    }

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Activate();
        ApplyAndroidWebViewSettings();
        LoadIfNeeded();
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        _viewModel.Deactivate();
        base.OnDisappearing();
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        if (ShortcutWebView.CanGoBack && _viewModel.ShowWebView)
        {
            ShortcutWebView.GoBack();
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (ShortcutWebView.CanGoBack && _viewModel.ShowWebView)
        {
            ShortcutWebView.GoBack();
            return;
        }

        await _viewModel.CloseCommand.ExecuteAsync(null);
    }

    private async void OnAddToHomeClicked(object? sender, EventArgs e)
    {
        var liveTitle = await TryReadDocumentTitleAsync();
        await _viewModel.SaveCurrentPageToStartPageAsync(liveTitle);
    }

    private void OnReloadRequested(object? sender, EventArgs e)
    {
        if (_viewModel.TargetUrl is null || !_viewModel.ShowWebView)
        {
            return;
        }

        _loadedUrl = _viewModel.TargetUrl;
        ShortcutWebView.Source = new UrlWebViewSource { Url = _loadedUrl.AbsoluteUri };
    }

    private void LoadIfNeeded()
    {
        if (_viewModel.TargetUrl is null || _viewModel.TargetUrl == _loadedUrl || !_viewModel.ShowWebView)
        {
            return;
        }

        _loadedUrl = _viewModel.TargetUrl;
        ShortcutWebView.Source = new UrlWebViewSource { Url = _loadedUrl.AbsoluteUri };
    }

    private void OnWebViewNavigating(object? sender, WebNavigatingEventArgs e)
    {
        if (!WebShortcutViewModel.IsAllowedNavigationUrl(e.Url))
        {
            _logger.LogWarning("Blocked non-http WebView navigation to {Url}", e.Url);
            e.Cancel = true;
        }
    }

    private async void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
    {
        if (e.Result == WebNavigationResult.Success)
        {
            _viewModel.OnLoadSucceeded(e.Url);
            ApplyAndroidWebViewSettings();
            var title = await TryReadDocumentTitleAsync();
            _viewModel.UpdatePageTitle(title);
        }
        else if (e.Result != WebNavigationResult.Cancel)
        {
            _logger.LogWarning("Web shortcut navigation failed ({Result}) for {Url}", e.Result, e.Url);
            _viewModel.OnLoadFailed();
        }
    }

    private async Task<string?> TryReadDocumentTitleAsync()
    {
        try
        {
            if (!_viewModel.ShowWebView)
            {
                return null;
            }

            var raw = await ShortcutWebView.EvaluateJavaScriptAsync("document.title");
            if (string.IsNullOrWhiteSpace(raw) || string.Equals(raw, "null", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            // On Android EvaluateJavaScriptAsync may return a JSON-escaped string or raw unquoted text.
            if (raw.Length >= 2 && raw[0] == '"' && raw[^1] == '"')
            {
                try
                {
                    return JsonSerializer.Deserialize<string>(raw)?.Trim();
                }
                catch (JsonException)
                {
                    return raw.Trim('"').Trim();
                }
            }

            return raw.Trim();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Reading document.title from WebShortcutPage failed; falling back to host name");
            return null;
        }
    }

    private void ApplyAndroidWebViewSettings()
    {
#if ANDROID
        if (ShortcutWebView.Handler?.PlatformView is Android.Webkit.WebView nativeWebView)
        {
            nativeWebView.Settings.JavaScriptEnabled = true;
            nativeWebView.Settings.DomStorageEnabled = true;
            nativeWebView.Settings.BuiltInZoomControls = true;
            nativeWebView.Settings.DisplayZoomControls = false;
            nativeWebView.Settings.SetSupportMultipleWindows(false);
        }
#endif
    }
}
