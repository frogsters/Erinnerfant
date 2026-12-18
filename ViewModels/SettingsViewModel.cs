using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Links;
using Erinnerfant.Services.PermissionOverview;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the settings start page: five separate thematic One UI style cards (issue #126), each with a subtle
/// header and one row per existing settings area. The former single-area groups (profile, games, training, demo) and the
/// setup assistant open their page directly. A group row opens its group page, unless only one of its areas is
/// available, in which case it opens that area directly. Rows of disabled features are hidden, an empty card is hidden,
/// and every row opens only while the admin tier is unlocked.
/// </summary>
public partial class SettingsViewModel : AdminViewModelBase
{
    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly IPermissionsOverviewService? _permissions;
    private readonly IDocumentViewer? _documents;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsViewModel"/> class.
    /// </summary>
    public SettingsViewModel(
        IAdminSessionService adminSession,
        IFeatureFlagService features,
        INavigationService navigation,
        ILogger<SettingsViewModel> logger,
        IPermissionsOverviewService? permissions = null,
        IDocumentViewer? documents = null)
        : base(adminSession, logger)
    {
        _features = features;
        _navigation = navigation;
        _permissions = permissions;
        _documents = documents;
    }

    /// <summary>Gets the thematic cards that still have an available row.</summary>
    public ObservableCollection<SettingsSectionViewModel> Sections { get; } = new();

    /// <summary>Shows the available cards and rows; called whenever the page appears.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        ErrorMessage = null;
        try
        {
            var sections = new List<SettingsSectionViewModel>();
            foreach (var section in SettingsGroupCatalog.Sections)
            {
                var rows = section.Items.Select(CreateRow).Where(row => row is not null).Select(row => row!).ToList();
                if (rows.Count == 0)
                {
                    continue;
                }

                var entries = new ObservableCollection<SettingsEntryViewModel>();
                for (var i = 0; i < rows.Count; i++)
                {
                    entries.Add(rows[i].ToEntry(showsDivider: i < rows.Count - 1));
                }

                sections.Add(new SettingsSectionViewModel(SettingsTexts.Get(section.TitleKey), entries, rows));
            }

            Sections.Clear();
            foreach (var section in sections)
            {
                Sections.Add(section);
            }

            await ShowPermissionsSummaryAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Loading the settings sections failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }

    private SettingsRow? CreateRow(SettingsSectionItem item)
    {
        switch (item)
        {
            case SettingsAreaItem area when FeatureRoutes.IsAvailable(area.Area.Route, _features):
                return new SettingsRow(
                    SettingsTexts.Get(area.Area.TitleKey),
                    SettingsTexts.Get(area.Area.DescriptionKey),
                    area.Area.Glyph,
                    () => OpenAreaAsync(area.Area),
                    area.Area);

            case SettingsGroupItem group:
                var areas = SettingsGroupAreas.Available(group.Group, _features);
                if (areas.Count == 0)
                {
                    return null;
                }

                var keywords = SettingsEntryViewModel.JoinKeywords(areas.Select(a => SettingsTexts.Get(a.TitleKey)));
                return areas.Count == 1
                    ? new SettingsRow(SettingsTexts.Get(group.Group.TitleKey), keywords, group.Group.Glyph, () => OpenAreaAsync(areas[0]), areas[0])
                    : new SettingsRow(SettingsTexts.Get(group.Group.TitleKey), keywords, group.Group.Glyph, () => OpenGroupAsync(group.Group.Id), null);

            case SettingsDocumentItem document:
                var title = SettingsTexts.Get(document.TitleKey);
                return new SettingsRow(
                    title,
                    SettingsTexts.Get(document.DescriptionKey),
                    document.Glyph,
                    () => OpenDocumentAsync(document.Document, title),
                    null);

            default:
                return null;
        }
    }

    /// <summary>Replaces the description of the permissions row with the live summary "X von Y erteilt" (issue #124).</summary>
    private async Task ShowPermissionsSummaryAsync()
    {
        if (_permissions is null || !_permissions.IsSupported)
        {
            return;
        }

        foreach (var section in Sections)
        {
            var index = section.Rows.FindIndex(r => r.Area?.Route == Routes.PermissionsSettings);
            if (index < 0)
            {
                continue;
            }

            try
            {
                var summary = PermissionsSettingsViewModel.FormatSummary(await _permissions.GetStatusesAsync());
                var row = section.Rows[index];
                section.Entries[index] = row.ToEntry(section.Entries[index].ShowsDivider, summary);
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Reading the permissions summary failed");
            }

            return;
        }
    }

    private Task OpenGroupAsync(string groupId) => RunAdminAsync(
        () => _navigation.PushAsync(Routes.SettingsGroup, new Dictionary<string, object> { [SettingsGroups.QueryKey] = groupId }),
        nameof(OpenGroupAsync));

    private Task OpenDocumentAsync(Uri document, string title) => RunAdminAsync(
        async () =>
        {
            if (_documents is not null)
            {
                await _documents.ShowAsync(document, title);
            }
        },
        nameof(OpenDocumentAsync));

    private Task OpenAreaAsync(SettingsAreaDefinition area) => RunAdminAsync(
        () => SettingsGroupAreas.OpenAsync(_navigation, area),
        nameof(OpenAreaAsync));
}

/// <summary>One thematic card of the settings start page (issue #126): a header and the rows of one rounded card.</summary>
public sealed class SettingsSectionViewModel
{
    internal SettingsSectionViewModel(
        string title,
        ObservableCollection<SettingsEntryViewModel> entries,
        List<SettingsRow> rows)
    {
        Title = title;
        Entries = entries;
        Rows = rows;
    }

    /// <summary>Gets the header above the card.</summary>
    public string Title { get; }

    /// <summary>Gets the rows of the card.</summary>
    public ObservableCollection<SettingsEntryViewModel> Entries { get; }

    /// <summary>Gets the rows with their target area, parallel to <see cref="Entries"/>.</summary>
    internal List<SettingsRow> Rows { get; }
}

/// <summary>A resolved row of a settings card before it becomes a <see cref="SettingsEntryViewModel"/>.</summary>
/// <param name="Title">Bold title.</param>
/// <param name="Subtitle">Gray subtitle.</param>
/// <param name="Glyph">Icon glyph.</param>
/// <param name="Open">Opens the row.</param>
/// <param name="Area">The area the row opens directly, or <see langword="null"/> for a group page.</param>
internal sealed record SettingsRow(
    string Title,
    string Subtitle,
    string Glyph,
    Func<Task> Open,
    SettingsAreaDefinition? Area)
{
    /// <summary>Creates the row view model, optionally with another subtitle such as the permissions summary.</summary>
    public SettingsEntryViewModel ToEntry(bool showsDivider, string? subtitle = null) =>
        new(Title, subtitle ?? Subtitle, Glyph, Open, showsDivider);
}

/// <summary>Filters the areas of a settings group by the enabled features.</summary>
internal static class SettingsGroupAreas
{
    /// <summary>Gets the areas of <paramref name="group"/> whose feature is enabled.</summary>
    public static IReadOnlyList<SettingsAreaDefinition> Available(SettingsGroupDefinition group, IFeatureFlagService features) =>
        group.Areas.Where(a => FeatureRoutes.IsAvailable(a.Route, features)).ToList();

    /// <summary>Replaces <paramref name="entries"/> with one row per area, each opened by <paramref name="open"/>.</summary>
    public static void Fill(
        ICollection<SettingsEntryViewModel> entries,
        IReadOnlyList<SettingsAreaDefinition> areas,
        Func<SettingsAreaDefinition, Task> open)
    {
        entries.Clear();
        for (var i = 0; i < areas.Count; i++)
        {
            var area = areas[i];
            entries.Add(new SettingsEntryViewModel(
                SettingsTexts.Get(area.TitleKey),
                SettingsTexts.Get(area.DescriptionKey),
                area.Glyph,
                () => open(area),
                showsDivider: i < areas.Count - 1));
        }
    }

    /// <summary>Opens the existing page of <paramref name="area"/> with its navigation parameters.</summary>
    public static Task OpenAsync(INavigationService navigation, SettingsAreaDefinition area) =>
        area.Query is null
            ? navigation.PushAsync(area.Route)
            : navigation.PushAsync(area.Route, new Dictionary<string, object>(area.Query));
}

/// <summary>Reads settings texts by resource name, so the group catalog stays free of resource lookups.</summary>
internal static class SettingsTexts
{
    /// <summary>Gets the German text of the resource <paramref name="key"/>.</summary>
    public static string Get(string key) =>
        AppResources.ResourceManager.GetString(key, AppResources.Culture) ?? key;
}
