using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.HomeWidgets;

namespace Erinnerfant.ViewModels.HomeWidgets;

/// <summary>
/// View model for the minimal in-app <c>WebShortcutPage</c> used when opening URL shortcuts
/// inside pinned kiosk mode (issue #160).
/// </summary>
public partial class WebShortcutViewModel : ObservableObject
{
    private readonly INavigationService _navigation;

    [ObservableProperty]
    private string title = AppResources.WebShortcutTitleFallback;

    [ObservableProperty]
    private Uri? targetUrl;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private bool hasError;

    [ObservableProperty]
    private string errorMessage = AppResources.WebShortcutOfflineMessage;

    /// <summary>Raised when the user taps Retry so the view reloads the WebView.</summary>
    public event EventHandler? ReloadRequested;

    /// <summary>Initializes a new instance of the <see cref="WebShortcutViewModel"/> class.</summary>
    public WebShortcutViewModel(INavigationService navigation)
    {
        _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
    }

    /// <summary>Gets a value indicating whether the WebView should be visible.</summary>
    public bool ShowWebView => TargetUrl is not null && !HasError;

    /// <summary>Applies navigation parameters for the shortcut page.</summary>
    public void ApplyParameters(string? rawUrl, string? pageTitle)
    {
        Title = string.IsNullOrWhiteSpace(pageTitle)
            ? AppResources.WebShortcutTitleFallback
            : pageTitle.Trim();

        if (ShortcutUrlValidator.TryNormalize(rawUrl, out var uri) && uri is not null)
        {
            TargetUrl = uri;
            HasError = false;
            IsLoading = true;
        }
        else
        {
            TargetUrl = null;
            IsLoading = false;
            HasError = true;
            ErrorMessage = AppResources.HomeWidgetShortcutsUrlInvalid;
        }

        OnPropertyChanged(nameof(ShowWebView));
    }

    /// <summary>Validates whether a WebView navigation target uses an allowed http/https scheme.</summary>
    public static bool IsAllowedNavigationUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    /// <summary>Marks loading as finished successfully.</summary>
    public void OnLoadSucceeded()
    {
        IsLoading = false;
        HasError = false;
        OnPropertyChanged(nameof(ShowWebView));
    }

    /// <summary>Marks loading as failed and shows the offline/retry card.</summary>
    public void OnLoadFailed()
    {
        IsLoading = false;
        HasError = true;
        ErrorMessage = AppResources.WebShortcutOfflineMessage;
        OnPropertyChanged(nameof(ShowWebView));
    }

    [RelayCommand]
    private void Retry()
    {
        if (TargetUrl is null)
        {
            return;
        }

        HasError = false;
        IsLoading = true;
        OnPropertyChanged(nameof(ShowWebView));
        ReloadRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private Task CloseAsync() => _navigation.GoBackAsync();
}
