using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.HomeWidgets;
using Erinnerfant.Services.Security;

namespace Erinnerfant.ViewModels.HomeWidgets;

/// <summary>
/// View model for the minimal in-app <c>WebShortcutPage</c> used when opening URL shortcuts
/// inside pinned kiosk mode (issues #160, #161).
/// </summary>
public partial class WebShortcutViewModel : ObservableObject
{
    private readonly INavigationService _navigation;
    private readonly IAdminSessionService? _adminSession;
    private readonly ISharedLinkCoordinator? _sharedLinks;

    [ObservableProperty]
    private string title = AppResources.WebShortcutTitleFallback;

    [ObservableProperty]
    private Uri? targetUrl;

    [ObservableProperty]
    private Uri? currentUrl;

    [ObservableProperty]
    private string? currentPageTitle;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private bool hasError;

    [ObservableProperty]
    private string errorMessage = AppResources.WebShortcutOfflineMessage;

    /// <summary>Raised when the user taps Retry so the view reloads the WebView.</summary>
    public event EventHandler? ReloadRequested;

    /// <summary>Initializes a new instance of the <see cref="WebShortcutViewModel"/> class.</summary>
    public WebShortcutViewModel(
        INavigationService navigation,
        IAdminSessionService? adminSession = null,
        ISharedLinkCoordinator? sharedLinks = null)
    {
        _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
        _adminSession = adminSession;
        _sharedLinks = sharedLinks;
    }

    /// <summary>Gets a value indicating whether the WebView should be visible.</summary>
    public bool ShowWebView => TargetUrl is not null && !HasError;

    /// <summary>
    /// Gets a value indicating whether the caregiver-only "Auf die Startseite" header action is visible (issue #161).
    /// Hidden while caregiver mode is locked so the senior view remains completely calm.
    /// </summary>
    public bool CanSaveToStartPage =>
        (_adminSession?.IsAdminUnlocked ?? false)
        && _sharedLinks is not null
        && CurrentUrl is not null
        && !HasError;

    /// <summary>Subscribes to caregiver session changes while the page is visible.</summary>
    public void Activate()
    {
        if (_adminSession is not null)
        {
            _adminSession.StateChanged -= OnAdminSessionChanged;
            _adminSession.StateChanged += OnAdminSessionChanged;
        }

        OnPropertyChanged(nameof(CanSaveToStartPage));
    }

    /// <summary>Unsubscribes from caregiver session changes when the page leaves the screen.</summary>
    public void Deactivate()
    {
        if (_adminSession is not null)
        {
            _adminSession.StateChanged -= OnAdminSessionChanged;
        }
    }

    /// <summary>Applies navigation parameters for the shortcut page.</summary>
    public void ApplyParameters(string? rawUrl, string? pageTitle)
    {
        Title = string.IsNullOrWhiteSpace(pageTitle)
            ? AppResources.WebShortcutTitleFallback
            : pageTitle.Trim();

        if (ShortcutUrlValidator.TryNormalize(rawUrl, out var uri) && uri is not null)
        {
            TargetUrl = uri;
            CurrentUrl = uri;
            CurrentPageTitle = string.IsNullOrWhiteSpace(pageTitle) ? null : pageTitle.Trim();
            HasError = false;
            IsLoading = true;
        }
        else
        {
            TargetUrl = null;
            CurrentUrl = null;
            CurrentPageTitle = null;
            IsLoading = false;
            HasError = true;
            ErrorMessage = AppResources.HomeWidgetShortcutsUrlInvalid;
        }

        OnPropertyChanged(nameof(ShowWebView));
        OnPropertyChanged(nameof(CanSaveToStartPage));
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

    /// <summary>Marks loading as finished successfully and records the current navigated URL.</summary>
    public void OnLoadSucceeded(string? navigatedUrl = null)
    {
        IsLoading = false;
        HasError = false;

        if (!string.IsNullOrWhiteSpace(navigatedUrl)
            && ShortcutUrlValidator.TryNormalize(navigatedUrl, out var uri)
            && uri is not null)
        {
            CurrentUrl = uri;
        }

        OnPropertyChanged(nameof(ShowWebView));
        OnPropertyChanged(nameof(CanSaveToStartPage));
    }

    /// <summary>Updates the captured live page title (for example from <c>document.title</c>).</summary>
    public void UpdatePageTitle(string? pageTitle)
    {
        var trimmed = pageTitle?.Trim();
        if (!string.IsNullOrWhiteSpace(trimmed))
        {
            CurrentPageTitle = trimmed;
        }
    }

    /// <summary>Marks loading as failed and shows the offline/retry card.</summary>
    public void OnLoadFailed()
    {
        IsLoading = false;
        HasError = true;
        ErrorMessage = AppResources.WebShortcutOfflineMessage;
        OnPropertyChanged(nameof(ShowWebView));
        OnPropertyChanged(nameof(CanSaveToStartPage));
    }

    /// <summary>
    /// Opens the save-shortcut flow for the currently displayed page when caregiver mode is unlocked (issue #161).
    /// </summary>
    public Task SaveCurrentPageToStartPageAsync(string? liveDocumentTitle = null)
    {
        if (!CanSaveToStartPage || CurrentUrl is null || _sharedLinks is null)
        {
            return Task.CompletedTask;
        }

        var candidateTitle = !string.IsNullOrWhiteSpace(liveDocumentTitle)
            ? liveDocumentTitle
            : CurrentPageTitle;
        var suggested = SharedLinkParser.SuggestTitle(candidateTitle, CurrentUrl);
        return _sharedLinks.OpenSaveFlowAsync(CurrentUrl, suggested);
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
        OnPropertyChanged(nameof(CanSaveToStartPage));
        ReloadRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private Task CloseAsync() => _navigation.GoBackAsync();

    private void OnAdminSessionChanged(object? sender, EventArgs e) =>
        OnPropertyChanged(nameof(CanSaveToStartPage));
}
