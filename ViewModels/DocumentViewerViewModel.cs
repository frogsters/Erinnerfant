using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Links;
using Erinnerfant.Services.Network;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the in-app document page (issue #145): holds the document URL and title, the loading and
/// offline/error state with retry, and restricts WebView navigation to the document's own host.
/// </summary>
public sealed partial class DocumentViewerViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private readonly IConnectivityChecker _connectivity;

    [ObservableProperty]
    private string title = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWebView))]
    private Uri? documentUrl;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWebView))]
    [NotifyPropertyChangedFor(nameof(ErrorTitle))]
    [NotifyPropertyChangedFor(nameof(ErrorHint))]
    private bool hasLoadError;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ErrorTitle))]
    [NotifyPropertyChangedFor(nameof(ErrorHint))]
    private bool isOffline;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNavigationNotice))]
    private string? navigationNotice;

    [ObservableProperty]
    private int reloadVersion;

    /// <summary>Initializes a new instance of the <see cref="DocumentViewerViewModel"/> class.</summary>
    public DocumentViewerViewModel(
        INavigationService navigation,
        IConnectivityChecker connectivity,
        ILogger<DocumentViewerViewModel> logger)
        : base(logger)
    {
        _navigation = navigation;
        _connectivity = connectivity;
    }

    /// <summary>Gets a value indicating whether the WebView itself is visible.</summary>
    public bool ShowWebView => DocumentUrl is not null && !HasLoadError;

    /// <summary>Gets a value indicating whether the notice about a blocked link is visible.</summary>
    public bool HasNavigationNotice => !string.IsNullOrEmpty(NavigationNotice);

    /// <summary>Gets the title of the error card: offline or a general load failure.</summary>
    public string ErrorTitle => IsOffline ? AppResources.DocumentViewerOfflineTitle : AppResources.DocumentViewerErrorTitle;

    /// <summary>Gets the friendly hint of the error card: offline or a general load failure.</summary>
    public string ErrorHint => IsOffline ? AppResources.DocumentViewerOfflineHint : AppResources.DocumentViewerErrorHint;

    /// <summary>Configures the view model with the document to show and the header title.</summary>
    public void Initialize(Uri? document, string? title)
    {
        Title = string.IsNullOrWhiteSpace(title) ? string.Empty : title.Trim();
        NavigationNotice = null;

        if (document is null || !document.IsAbsoluteUri
            || (document.Scheme != Uri.UriSchemeHttps && document.Scheme != Uri.UriSchemeHttp))
        {
            DocumentUrl = null;
            IsLoading = false;
            IsOffline = false;
            HasLoadError = true;
            return;
        }

        DocumentUrl = document;
        StartLoading();
    }

    /// <summary>Returns whether the WebView may navigate to <paramref name="targetUrl"/>; otherwise shows a short notice.</summary>
    public bool ShouldAllowNavigation(string? targetUrl)
    {
        if (DocumentUrl is null)
        {
            return false;
        }

        if (DocumentNavigationPolicy.IsAllowed(targetUrl, DocumentUrl))
        {
            NavigationNotice = null;
            return true;
        }

        Logger.LogInformation("Blocked navigation to {Url} in the document viewer", targetUrl);
        NavigationNotice = AppResources.DocumentViewerLinkBlocked;
        return false;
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
        if (!succeeded)
        {
            IsOffline = !_connectivity.HasInternetAccess;
            HasLoadError = true;
        }
    }

    /// <summary>Loads the document again after an error.</summary>
    [RelayCommand]
    private void Retry()
    {
        if (DocumentUrl is null)
        {
            return;
        }

        StartLoading();
        ReloadVersion++;
    }

    /// <summary>Closes the document page and returns to the page it was opened from.</summary>
    [RelayCommand]
    private Task CloseAsync() => _navigation.GoBackAsync();

    private void StartLoading()
    {
        NavigationNotice = null;
        HasLoadError = false;
        IsOffline = !_connectivity.HasInternetAccess;
        if (IsOffline)
        {
            IsLoading = false;
            HasLoadError = true;
            return;
        }

        IsLoading = true;
    }
}
