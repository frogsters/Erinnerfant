using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.PermissionOverview;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of one settings group page (issue #74): the existing settings areas of the group as One UI style rows.
/// Each row opens the unchanged existing settings page of its area.
/// </summary>
public partial class SettingsGroupViewModel : AdminViewModelBase
{
    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly IPermissionsOverviewService? _permissions;
    private string? _groupId;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsGroupViewModel"/> class.
    /// </summary>
    public SettingsGroupViewModel(
        IAdminSessionService adminSession,
        IFeatureFlagService features,
        INavigationService navigation,
        ILogger<SettingsGroupViewModel> logger,
        IPermissionsOverviewService? permissions = null)
        : base(adminSession, logger)
    {
        _features = features;
        _navigation = navigation;
        _permissions = permissions;
    }

    /// <summary>Gets the title of the group shown in the page header.</summary>
    public string Title { get; private set; } = AppResources.SettingsTitle;

    /// <summary>Gets the rows of the available settings areas of the group.</summary>
    public ObservableCollection<SettingsEntryViewModel> Entries { get; } = new();

    /// <summary>Chooses the group from the navigation query.</summary>
    public void ApplyQuery(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.TryGetValue(SettingsGroups.QueryKey, out var value))
        {
            _groupId = value?.ToString();
        }
    }

    /// <summary>Shows the available areas of the chosen group; called whenever the page appears.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        ErrorMessage = null;
        try
        {
            var group = SettingsGroupCatalog.Find(_groupId);
            Entries.Clear();
            if (group is null)
            {
                Logger.LogWarning("Unknown settings group '{Group}'", _groupId);
                ErrorMessage = AppResources.ErrorGeneric;
                return;
            }

            Title = SettingsTexts.Get(group.TitleKey);
            OnPropertyChanged(nameof(Title));
            var areas = SettingsGroupAreas.Available(group, _features);
            SettingsGroupAreas.Fill(Entries, areas, OpenAsync);
            await ShowPermissionsSummaryAsync(areas);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Loading the settings group failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }

    /// <summary>Replaces the description of the permissions row with the live summary "X von Y erteilt" (issue #124).</summary>
    private async Task ShowPermissionsSummaryAsync(IReadOnlyList<SettingsAreaDefinition> areas)
    {
        var index = areas.ToList().FindIndex(a => a.Route == Routes.PermissionsSettings);
        if (_permissions is null || !_permissions.IsSupported || index < 0)
        {
            return;
        }

        try
        {
            var summary = PermissionsSettingsViewModel.FormatSummary(await _permissions.GetStatusesAsync());
            var area = areas[index];
            Entries[index] = new SettingsEntryViewModel(
                SettingsTexts.Get(area.TitleKey),
                summary,
                area.Glyph,
                () => OpenAsync(area),
                showsDivider: index < areas.Count - 1);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Reading the permissions summary failed");
        }
    }

    private Task OpenAsync(SettingsAreaDefinition area) => RunAdminAsync(
        () => SettingsGroupAreas.OpenAsync(_navigation, area),
        nameof(OpenAsync));
}
