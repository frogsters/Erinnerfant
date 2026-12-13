using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the settings start page (issue #74): one One UI style entry per settings group. A group opens its own
/// page with its settings areas. Groups whose areas all belong to disabled features are hidden, and every group opens
/// only while the admin tier is unlocked.
/// </summary>
public partial class SettingsViewModel : AdminViewModelBase
{
    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsViewModel"/> class.
    /// </summary>
    public SettingsViewModel(
        IAdminSessionService adminSession,
        IFeatureFlagService features,
        INavigationService navigation,
        ILogger<SettingsViewModel> logger)
        : base(adminSession, logger)
    {
        _features = features;
        _navigation = navigation;
    }

    /// <summary>Gets the entries of the available settings groups.</summary>
    public ObservableCollection<SettingsEntryViewModel> Groups { get; } = new();

    /// <summary>Shows the groups that still have an available settings area; called whenever the page appears.</summary>
    [RelayCommand]
    private void Load()
    {
        ErrorMessage = null;
        try
        {
            var groups = SettingsGroupCatalog.Groups
                .Select(group => (Group: group, Areas: SettingsGroupAreas.Available(group, _features)))
                .Where(g => g.Areas.Count > 0)
                .ToList();

            Groups.Clear();
            for (var i = 0; i < groups.Count; i++)
            {
                var (group, areas) = groups[i];
                Groups.Add(new SettingsEntryViewModel(
                    SettingsTexts.Get(group.TitleKey),
                    SettingsEntryViewModel.JoinKeywords(areas.Select(a => SettingsTexts.Get(a.TitleKey))),
                    group.Glyph,
                    () => OpenGroupAsync(group.Id),
                    showsDivider: i < groups.Count - 1));
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Loading the settings groups failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }

    private Task OpenGroupAsync(string groupId) => RunAdminAsync(
        () => _navigation.PushAsync(Routes.SettingsGroup, new Dictionary<string, object> { [SettingsGroups.QueryKey] = groupId }),
        nameof(OpenGroupAsync));
}

/// <summary>Filters the areas of a settings group by the enabled features.</summary>
internal static class SettingsGroupAreas
{
    /// <summary>Gets the areas of <paramref name="group"/> whose feature is enabled.</summary>
    public static IReadOnlyList<SettingsAreaDefinition> Available(SettingsGroupDefinition group, IFeatureFlagService features) =>
        group.Areas.Where(a => FeatureRoutes.IsAvailable(a.Route, features)).ToList();
}

/// <summary>Reads settings texts by resource name, so the group catalog stays free of resource lookups.</summary>
internal static class SettingsTexts
{
    /// <summary>Gets the German text of the resource <paramref name="key"/>.</summary>
    public static string Get(string key) =>
        AppResources.ResourceManager.GetString(key, AppResources.Culture) ?? key;
}
