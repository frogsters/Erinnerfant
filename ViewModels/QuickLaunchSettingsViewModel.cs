using System.Collections.ObjectModel;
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
/// drawer "Alle Apps", which of them appear as favorites on the start page (issue #65), and in which order.
/// </summary>
public sealed partial class QuickLaunchSettingsViewModel : AdminViewModelBase
{
    /// <summary>Number of installed apps from which on the search field is shown.</summary>
    public const int SearchThreshold = 8;

    private readonly IQuickLaunchAppSettingsService _quickLaunch;
    private readonly IInstalledAppCatalog _catalog;
    private readonly IExternalAppPolicy _policy;
    private readonly List<QuickLaunchAppOptionViewModel> _allOptions = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsUnsupported))]
    private bool isSupported = true;

    [ObservableProperty]
    private bool hasNoApps;

    [ObservableProperty]
    private bool isKioskActive;

    [ObservableProperty]
    private bool hasNoSelection = true;

    [ObservableProperty]
    private bool hasNoFavorites;

    [ObservableProperty]
    private bool hasNoMatches;

    [ObservableProperty]
    private bool isSearchVisible;

    [ObservableProperty]
    private string searchText = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="QuickLaunchSettingsViewModel"/> class.
    /// </summary>
    public QuickLaunchSettingsViewModel(
        IQuickLaunchAppSettingsService quickLaunch,
        IInstalledAppCatalog catalog,
        IExternalAppPolicy policy,
        IAdminSessionService adminSession,
        ILogger<QuickLaunchSettingsViewModel> logger)
        : base(adminSession, logger)
    {
        _quickLaunch = quickLaunch;
        _catalog = catalog;
        _policy = policy;
    }

    /// <summary>Gets a value indicating whether the device cannot list or start other apps.</summary>
    public bool IsUnsupported => !IsSupported;

    /// <summary>Gets the approved apps in the order of the start page.</summary>
    public ObservableCollection<QuickLaunchSelectedAppViewModel> SelectedApps { get; } = new();

    /// <summary>Gets the installed apps matching <see cref="SearchText"/>.</summary>
    public ObservableCollection<QuickLaunchAppOptionViewModel> Options { get; } = new();

    /// <summary>Reads the installed apps and the choice again; called whenever the page appears.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAdminAsync(async () =>
    {
        IsSupported = _catalog.IsSupported;
        IsKioskActive = !_policy.AreExternalAppsAllowed;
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
