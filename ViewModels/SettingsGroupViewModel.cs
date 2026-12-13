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
/// View model of one settings group page (issue #74): the existing settings areas of the group as One UI style rows.
/// Each row opens the unchanged existing settings page of its area.
/// </summary>
public partial class SettingsGroupViewModel : AdminViewModelBase
{
    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private string? _groupId;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsGroupViewModel"/> class.
    /// </summary>
    public SettingsGroupViewModel(
        IAdminSessionService adminSession,
        IFeatureFlagService features,
        INavigationService navigation,
        ILogger<SettingsGroupViewModel> logger)
        : base(adminSession, logger)
    {
        _features = features;
        _navigation = navigation;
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
    private void Load()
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
            for (var i = 0; i < areas.Count; i++)
            {
                var area = areas[i];
                Entries.Add(new SettingsEntryViewModel(
                    SettingsTexts.Get(area.TitleKey),
                    SettingsTexts.Get(area.DescriptionKey),
                    area.Glyph,
                    () => OpenAsync(area),
                    showsDivider: i < areas.Count - 1));
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Loading the settings group failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }

    private Task OpenAsync(SettingsAreaDefinition area) => RunAdminAsync(
        () => area.Query is null
            ? _navigation.PushAsync(area.Route)
            : _navigation.PushAsync(area.Route, new Dictionary<string, object>(area.Query)),
        nameof(OpenAsync));
}
