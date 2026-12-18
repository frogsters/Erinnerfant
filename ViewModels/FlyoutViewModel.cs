using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Home;
using Erinnerfant.Services.Links;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the flyout menu: the enabled daily functions for everyone, the admin pages only while
/// the admin tier is unlocked, and the privacy policy and the caregiver access at the bottom.
/// </summary>
public partial class FlyoutViewModel : ObservableObject
{
    private readonly IAdminSessionService _adminSession;
    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly IWebLinkLauncher _webLinks;
    private readonly IDialogService _dialogs;
    private readonly ILogger<FlyoutViewModel> _logger;
    private readonly IReadOnlyList<NavigationItemViewModel> _userItems;
    private readonly IReadOnlyList<NavigationItemViewModel> _adminItems;
    private string? _currentRoute;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccessTitle), nameof(AccessGlyph), nameof(HeaderHint))]
    private bool isAdminUnlocked;

    /// <summary>
    /// Initializes a new instance of the <see cref="FlyoutViewModel"/> class.
    /// </summary>
    public FlyoutViewModel(
        IAdminSessionService adminSession,
        IFeatureFlagService features,
        INavigationService navigation,
        IHomeNavigationService home,
        IWebLinkLauncher webLinks,
        IDialogService dialogs,
        ILogger<FlyoutViewModel> logger)
    {
        _adminSession = adminSession;
        _features = features;
        _navigation = navigation;
        _webLinks = webLinks;
        _dialogs = dialogs;
        _logger = logger;

        _userItems = new[]
        {
            new NavigationItemViewModel(Routes.Main, AppResources.NavStart, Icons.Home, _ => home.GoHomeAsync()),
            new NavigationItemViewModel(Routes.Tasks, AppResources.NavTasks, Icons.Tasks, navigation.GoToAsync),
            new NavigationItemViewModel(Routes.Diary, AppResources.NavDiary, Icons.Diary, navigation.GoToAsync),
            new NavigationItemViewModel(Routes.LogEvent, AppResources.NavLogEvent, Icons.LogEvent, navigation.GoToAsync),
            new NavigationItemViewModel(Routes.Appointments, AppResources.NavAppointments, Icons.Appointments, navigation.GoToAsync),
            new NavigationItemViewModel(Routes.Lists, AppResources.NavLists, Icons.Lists, navigation.GoToAsync),
            new NavigationItemViewModel(Routes.ContactsTab, AppResources.NavContacts, Icons.Contacts, navigation.GoToAsync),
            new NavigationItemViewModel(Routes.PlacesOverview, AppResources.NavPlaces, Icons.Place, navigation.GoToAsync),
            new NavigationItemViewModel(Routes.News, AppResources.NavNews, Icons.RssFeed, navigation.GoToAsync),
            new NavigationItemViewModel(Routes.Galleries, AppResources.NavGalleries, Icons.PhotoLibrary, navigation.GoToAsync),
            new NavigationItemViewModel(Routes.Games, AppResources.NavGames, Icons.Games, navigation.GoToAsync)
        };
        _adminItems = new[]
        {
            // The settings areas are tiles of the settings start page.
            new NavigationItemViewModel(Routes.Settings, AppResources.NavSettings, Icons.Settings, navigation.GoToAsync)
        };

        _adminSession.StateChanged += (_, _) => MainThread.BeginInvokeOnMainThread(RefreshItems);
        _features.FlagsChanged += (_, _) => MainThread.BeginInvokeOnMainThread(RefreshItems);
        RefreshItems();
    }

    /// <summary>Gets the visible menu entries of the current tier.</summary>
    public ObservableCollection<NavigationItemViewModel> Items { get; } = new();

    /// <summary>Gets the line below the app name; it signals the active caregiver mode.</summary>
    public string HeaderHint => IsAdminUnlocked ? AppResources.NavCaregiverModeActive : AppResources.NavMenuTagline;

    /// <summary>Gets the caption of the caregiver entry at the bottom of the menu.</summary>
    public string AccessTitle => IsAdminUnlocked ? AppResources.NavCaregiverExit : AppResources.NavCaregiverAccess;

    /// <summary>Gets the icon of the caregiver entry.</summary>
    public string AccessGlyph => IsAdminUnlocked ? Icons.Logout : Icons.Lock;

    /// <summary>Marks the entry for the page shown at <paramref name="location"/> (e.g. <c>//MainPage</c>).</summary>
    public void UpdateSelection(string? location)
    {
        _currentRoute = location?.Trim('/').Split('/').FirstOrDefault();
        foreach (var item in Items)
        {
            item.IsSelected = item.Route == _currentRoute;
        }
    }

    /// <summary>Opens the admin PIN entry, or ends the caregiver mode and returns to the start page.</summary>
    [RelayCommand]
    private async Task ToggleAccessAsync()
    {
        try
        {
            if (_adminSession.IsAdminUnlocked)
            {
                _adminSession.Lock(AdminLockReason.Exited);
                await _navigation.GoToAsync(Routes.Main);
            }
            else
            {
                await _navigation.PushAsync(Routes.PinEntry, PinEntryViewModel.CreateParameters(PinEntryMode.UnlockAdmin, Routes.Settings));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Switching the caregiver mode failed");
        }
    }

    /// <summary>Opens the public privacy policy; if no browser opens it, tells where to find it.</summary>
    [RelayCommand]
    private async Task OpenPrivacyPolicyAsync()
    {
        try
        {
            if (!await _webLinks.OpenAsync(AppLinks.PrivacyPolicy))
            {
                await _dialogs.AlertAsync(
                    AppResources.NavPrivacyPolicy,
                    string.Format(AppResources.Culture, AppResources.PrivacyPolicyOpenFailed, AppLinks.PrivacyPolicy),
                    AppResources.CommonClose);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Showing the privacy policy failed");
        }
    }

    private void RefreshItems()
    {
        IsAdminUnlocked = _adminSession.IsAdminUnlocked;
        Items.Clear();
        var items = IsAdminUnlocked ? _userItems.Concat(_adminItems) : _userItems;
        foreach (var item in items.Where(i => FeatureRoutes.IsAvailable(i.Route, _features)))
        {
            item.IsSelected = item.Route == _currentRoute;
            Items.Add(item);
        }
    }
}
