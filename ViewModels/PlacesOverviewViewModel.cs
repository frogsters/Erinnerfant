using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Places;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The places overview (issue #77): a large switch between map and list, the pins of places, suggestions and unnamed
/// stays, the fold-out list of places and, if the admin allows it, a button to add a place.
/// </summary>
public sealed partial class PlacesOverviewViewModel : ViewModelBase
{
    private readonly IPlaceOverviewService _overview;
    private readonly ISettingsService _settings;
    private readonly IMapLauncher _maps;
    private readonly INavigationService _navigation;
    private PlaceOverview _data = PlaceOverview.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsListMode))]
    private bool isMapMode = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UnnamedFilterText))]
    private bool showUnnamedClusters = true;

    [ObservableProperty]
    private bool canAddPlace;

    [ObservableProperty]
    private IReadOnlyList<PlaceOverviewRowViewModel> mapRows = [];

    [ObservableProperty]
    private GeoBounds? bounds;

    [ObservableProperty]
    private PlaceOverviewRowViewModel? focused;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlacesOverviewViewModel"/> class.
    /// </summary>
    public PlacesOverviewViewModel(
        IPlaceOverviewService overview,
        ISettingsService settings,
        IMapLauncher maps,
        INavigationService navigation,
        ILogger<PlacesOverviewViewModel> logger)
        : base(logger)
    {
        _overview = overview;
        _settings = settings;
        _maps = maps;
        _navigation = navigation;
    }

    /// <summary>Gets the action sheet of this page.</summary>
    public WidgetActionMenuViewModel Menus { get; } = new();

    /// <summary>Gets the rows of the list: places and vehicles.</summary>
    public ObservableCollection<PlaceOverviewRowViewModel> Rows { get; } = new();

    /// <summary>Gets a value indicating whether the list is shown.</summary>
    public bool IsListMode => !IsMapMode;

    /// <summary>Gets a value indicating whether the list is empty.</summary>
    public bool IsListEmpty => Rows.Count == 0;

    /// <summary>Gets the caption of the filter of unnamed places.</summary>
    public string UnnamedFilterText => ShowUnnamedClusters ? AppResources.PlacesOverviewHideUnnamed : AppResources.PlacesOverviewShowUnnamed;

    /// <summary>Gets the filter of the map.</summary>
    public PlaceOverviewFilter Filter => new(ShowUnnamedClusters, _settings.Current.SimpleView);

    /// <summary>Gets the color role of a pin: suggestions use the contrast color.</summary>
    public static bool UsesContrastColor(PlaceOverviewRowViewModel row) => row?.Item.Kind == PlaceOverviewKind.Suggestion;

    /// <summary>Reads the places again.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        _data = await _overview.GetOverviewAsync();
        var settings = _settings.Current;
        CanAddPlace = PlaceAddPolicy.CanUserAdd(settings.PlaceAddPermission, settings.SimpleView);
        Rows.Clear();
        foreach (var item in _data.ListItems())
        {
            Rows.Add(CreateRow(item));
        }

        OnPropertyChanged(nameof(IsListEmpty));
        RefreshMap();
    });

    /// <summary>Shows the map.</summary>
    [RelayCommand]
    private void ShowMap() => IsMapMode = true;

    /// <summary>Shows the list.</summary>
    [RelayCommand]
    private void ShowList() => IsMapMode = false;

    /// <summary>Shows or hides the unnamed places on the map.</summary>
    [RelayCommand]
    private void ToggleUnnamed()
    {
        ShowUnnamedClusters = !ShowUnnamedClusters;
        RefreshMap();
    }

    /// <summary>Opens the action sheet of the pin with <paramref name="id"/>.</summary>
    public void OpenPin(Guid id) => MapRows.FirstOrDefault(r => r.Item.Id == id)?.OpenMenu();

    /// <summary>Opens the form for a new place, if the admin allows it.</summary>
    [RelayCommand]
    private Task AddPlaceAsync() => RunSafeAsync(async () =>
    {
        if (!CanAddPlace)
        {
            return;
        }

        await _navigation.PushAsync(Routes.PlaceAdd, PlaceAddPolicy.CreateUserAddParameters());
    });

    private void RefreshMap()
    {
        var filter = Filter;
        MapRows = _data.MapItems(filter).Select(CreateRow).ToList();
        Bounds = _data.Bounds(filter);
    }

    private PlaceOverviewRowViewModel CreateRow(PlaceOverviewItem item)
    {
        var actions = new List<(string, string, Func<Task>)>();
        if (item.Position is { } position)
        {
            actions.Add((AppResources.MenuActionDirections, Icons.Directions, () => OpenMapAsync(() => _maps.NavigateAsync(position, item.Name))));
            actions.Add((AppResources.MenuActionShowOnMap, Icons.Map, () => OpenMapAsync(() => _maps.ShowAsync(position, item.Name))));
        }

        return new PlaceOverviewRowViewModel(
            item,
            actions,
            row => row.Item.Position is { } p ? OpenMapAsync(() => _maps.NavigateAsync(p, row.Name)) : Task.CompletedTask,
            row =>
            {
                IsMapMode = true;
                Focused = row;
            },
            Menus);
    }

    private Task OpenMapAsync(Func<Task<bool>> open) => RunSafeAsync(async () =>
    {
        Menus.CloseAll();
        if (!await open())
        {
            ErrorMessage = AppResources.DashboardMapUnavailable;
        }
    });
}
