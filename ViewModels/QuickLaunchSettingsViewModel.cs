using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Apps;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the quick-launch settings (issue #38, admin tier): which installed apps the admin approves for the app
/// drawer "Alle Apps", which of them appear as favorites on the start page (issue #65), and in which order; and whether the
/// tiles show notification badges, which need the notification access (issue #65).
/// </summary>
public sealed partial class QuickLaunchSettingsViewModel : AdminViewModelBase
{
    /// <summary>Number of installed apps from which on the search field is shown.</summary>
    public const int SearchThreshold = 8;

    private readonly IQuickLaunchAppSettingsService _quickLaunch;
    private readonly IInstalledAppCatalog _catalog;
    private readonly IExternalAppPolicy _policy;
    private readonly IAppNotificationBadgeService _badges;
    private readonly List<QuickLaunchAppOptionViewModel> _allOptions = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsUnsupported))]
    private bool isSupported = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsNoApps))]
    private bool hasNoApps;

    [ObservableProperty]
    private bool isKioskActive;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsNoSelection))]
    private bool hasNoSelection = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsNoFavorites))]
    private bool hasNoFavorites;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsNoMatches))]
    private bool hasNoMatches;

    [ObservableProperty]
    private bool isSearchVisible;

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NeedsBadgeAccess))]
    private bool showBadges = true;

    [ObservableProperty]
    private bool areBadgesSupported;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NeedsBadgeAccess))]
    private bool hasBadgeAccess;

    /// <summary>
    /// Initializes a new instance of the <see cref="QuickLaunchSettingsViewModel"/> class.
    /// </summary>
    public QuickLaunchSettingsViewModel(
        IQuickLaunchAppSettingsService quickLaunch,
        IInstalledAppCatalog catalog,
        IExternalAppPolicy policy,
        IAppNotificationBadgeService badges,
        IAdminSessionService adminSession,
        ILogger<QuickLaunchSettingsViewModel> logger)
        : base(adminSession, logger)
    {
        _quickLaunch = quickLaunch;
        _catalog = catalog;
        _policy = policy;
        _badges = badges;
    }

    /// <summary>Gets a value indicating whether the device cannot list or start other apps.</summary>
    public bool IsUnsupported => !IsSupported;

    /// <summary>
    /// Gets a value indicating whether the installed apps are being read (issue #118). The page shows a spinner with
    /// "Apps werden geladen…" instead of the lists meanwhile.
    /// </summary>
    public bool IsLoading => IsBusy;

    /// <summary>Gets a value indicating whether the hint that no app is approved is shown; hidden while loading.</summary>
    public bool ShowsNoSelection => HasNoSelection && !IsLoading;

    /// <summary>Gets a value indicating whether the hint that no approved app is a favorite is shown; hidden while loading.</summary>
    public bool ShowsNoFavorites => HasNoFavorites && !IsLoading;

    /// <summary>Gets a value indicating whether the hint that the device has no launchable apps is shown; hidden while loading.</summary>
    public bool ShowsNoApps => HasNoApps && !IsLoading;

    /// <summary>Gets a value indicating whether the hint that no app matches the search is shown; hidden while loading.</summary>
    public bool ShowsNoMatches => HasNoMatches && !IsLoading;

    /// <summary>Gets a value indicating whether the card with the installed apps is shown; hidden while loading.</summary>
    public bool ShowsApps => HasApps && !IsLoading;

    /// <summary>Gets a value indicating whether the badges are on but cannot show anything until the notification access is granted.</summary>
    public bool NeedsBadgeAccess => ShowBadges && !HasBadgeAccess;

    /// <summary>Gets the approved apps in the order of the start page.</summary>
    public ObservableCollection<QuickLaunchSelectedAppViewModel> SelectedApps { get; } = new();

    /// <summary>Gets the installed apps matching <see cref="SearchText"/>.</summary>
    public ObservableCollection<QuickLaunchAppOptionViewModel> Options { get; } = new();

    /// <summary>Gets a value indicating whether the list of installed apps has entries to show.</summary>
    public bool HasApps => Options.Count > 0;

    /// <inheritdoc />
    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName == nameof(IsBusy))
        {
            OnPropertyChanged(nameof(IsLoading));
            OnPropertyChanged(nameof(ShowsNoSelection));
            OnPropertyChanged(nameof(ShowsNoFavorites));
            OnPropertyChanged(nameof(ShowsNoApps));
            OnPropertyChanged(nameof(ShowsNoMatches));
            OnPropertyChanged(nameof(ShowsApps));
        }
    }

    /// <summary>Reads the installed apps and the choice again; called whenever the page appears.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAdminAsync(async () =>
    {
        IsSupported = _catalog.IsSupported;
        IsKioskActive = !_policy.AreExternalAppsAllowed;
        RefreshBadgeState();
        var installed = IsSupported ? await _catalog.GetLaunchableAppsAsync() : [];
        var chosen = _quickLaunch.PackageNames;
        var chosenSet = chosen.ToHashSet(StringComparer.Ordinal);
        var favorites = _quickLaunch.FavoritePackageNames.ToHashSet(StringComparer.Ordinal);

        _allOptions.Clear();
        _allOptions.AddRange(installed.Select(app => new QuickLaunchAppOptionViewModel(app, chosenSet.Contains(app.PackageName), OnOptionChanged)));

        SelectedApps.Clear();
        foreach (var entry in QuickLaunchEntry.Resolve(chosen, installed))
        {
            SelectedApps.Add(CreateSelected(entry, favorites.Contains(entry.PackageName)));
        }

        HasNoApps = IsSupported && _allOptions.Count == 0;
        IsSearchVisible = _allOptions.Count > SearchThreshold;
        ApplyFilter();
        UpdateSelectionState();
    });

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnShowBadgesChanged(bool value)
    {
        if (!AdminSession.IsAdminUnlocked || value == _quickLaunch.ShowBadges)
        {
            return;
        }

        try
        {
            ErrorMessage = null;
            _quickLaunch.SetShowBadges(value);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Saving the badge switch failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }

    /// <summary>Opens the system setting where the notification access of Erinnerfant is granted; read again when the page appears.</summary>
    [RelayCommand]
    private void OpenBadgeAccess() => _badges.OpenAccessSettings();

    private void RefreshBadgeState()
    {
        AreBadgesSupported = _badges.IsSupported;
        HasBadgeAccess = _badges.HasAccess;
        ShowBadges = _quickLaunch.ShowBadges;
    }

    private QuickLaunchSelectedAppViewModel CreateSelected(QuickLaunchEntry entry, bool isFavorite) =>
        new(entry, Move, Remove, isFavorite, _ => Save());

    private void OnOptionChanged(QuickLaunchAppOptionViewModel option)
    {
        var existing = SelectedApps.FirstOrDefault(a => a.PackageName == option.PackageName);
        if (option.IsSelected && existing is null)
        {
            // Newly approved apps join at the end, so the order the admin already set stays as it is. Decision (issue #65): they
            // start as favorites on the start page, like every app before the favorites existed; the admin can switch that off.
            SelectedApps.Add(CreateSelected(new QuickLaunchEntry(option.PackageName, option.App), isFavorite: true));
        }
        else if (!option.IsSelected && existing is not null)
        {
            SelectedApps.Remove(existing);
        }

        Save();
    }

    private void Move(QuickLaunchSelectedAppViewModel app, int offset)
    {
        var index = SelectedApps.IndexOf(app);
        var target = index + offset;
        if (index < 0 || target < 0 || target >= SelectedApps.Count)
        {
            return;
        }

        SelectedApps.Move(index, target);
        Save();
    }

    private void Remove(QuickLaunchSelectedAppViewModel app)
    {
        if (!SelectedApps.Remove(app))
        {
            return;
        }

        _allOptions.FirstOrDefault(o => o.PackageName == app.PackageName)?.SetSilently(false);
        Save();
    }

    private void ApplyFilter()
    {
        Options.Clear();
        foreach (var option in _allOptions.Where(o => o.Matches(SearchText)))
        {
            Options.Add(option);
        }

        HasNoMatches = _allOptions.Count > 0 && Options.Count == 0;
        OnPropertyChanged(nameof(HasApps));
        OnPropertyChanged(nameof(ShowsApps));
    }

    private void UpdateSelectionState()
    {
        for (var i = 0; i < SelectedApps.Count; i++)
        {
            SelectedApps[i].CanMoveUp = i > 0;
            SelectedApps[i].CanMoveDown = i < SelectedApps.Count - 1;
        }

        HasNoSelection = SelectedApps.Count == 0;
        HasNoFavorites = !HasNoSelection && !SelectedApps.Any(a => a.IsFavorite);
    }

    private void Save()
    {
        UpdateSelectionState();
        if (!AdminSession.IsAdminUnlocked)
        {
            Logger.LogWarning("Saving the quick-launch apps refused: admin tier is locked");
            return;
        }

        try
        {
            ErrorMessage = null;
            _quickLaunch.Save(
                SelectedApps.Select(a => a.PackageName).ToList(),
                SelectedApps.Where(a => a.IsFavorite).Select(a => a.PackageName).ToList());
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Saving the quick-launch apps failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }
}
