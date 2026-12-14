using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Places;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Theming;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The place widgets on the start page (issue #29) as a list or as a grid of two. Without a choice in the settings
/// the home comes first, then the most visited places with a known position.
/// </summary>
public sealed partial class DashboardPlacesViewModel : DashboardWidgetSectionViewModel
{
    /// <summary>Most places shown by the automatic choice.</summary>
    public const int MaxPlaces = 4;

    private readonly IPlaceService _places;
    private readonly IFeatureFlagService _features;
    private readonly IMapLauncher _maps;
    private readonly WidgetActionMenuViewModel _menus;
    private readonly IDashboardWidgetSettingsService _widgets;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardPlacesViewModel"/> class.
    /// </summary>
    public DashboardPlacesViewModel(
        IPlaceService places,
        IFeatureFlagService features,
        IMapLauncher maps,
        WidgetActionMenuViewModel menus,
        IDashboardWidgetSettingsService widgets,
        ISettingsService settings,
        IUiDispatcher dispatcher,
        ILogger<DashboardPlacesViewModel> logger)
        : base(logger, settings, dispatcher, ResponsiveGridColumns.Widgets)
    {
        _places = places;
        _features = features;
        _maps = maps;
        _menus = menus;
        _widgets = widgets;
    }

    /// <summary>Gets the place widgets shown.</summary>
    public ObservableCollection<PlaceTileViewModel> Places { get; } = new();

    /// <summary>Gets the <see cref="Places"/> in rows that share the full width, up to two for the text size, for the grid layout.</summary>
    public ObservableCollection<PlaceWidgetRow> Rows { get; } = new();

    /// <summary>Gets a value indicating whether <paramref name="place"/> can appear on the start page: it has a position and is no vehicle.</summary>
    public static bool IsCandidate(Place place) => place.HasCoordinates && place.Icon != PlaceIcon.Car;

    /// <summary>Automatic choice for the start page: home first, then by visits, then by name; vehicles are left out.</summary>
    public static IEnumerable<Place> Select(IEnumerable<Place> places) =>
        Order(places.Where(IsCandidate)).Take(MaxPlaces);

    /// <summary>
    /// Places for the start page: the places chosen in the settings in the order of <see cref="Select(IEnumerable{Place})"/>,
    /// or the automatic choice while no place is chosen.
    /// </summary>
    public static IEnumerable<Place> Select(IEnumerable<Place> places, IReadOnlySet<Guid> selectedIds)
    {
        ArgumentNullException.ThrowIfNull(selectedIds);

        // Decision: a manual choice is deliberately not capped by MaxPlaces, so a place the caregiver switched on
        // is never silently hidden; only the automatic fallback needs the cap to stay compact.
        return selectedIds.Count == 0
            ? Select(places)
            : Order(places.Where(p => IsCandidate(p) && selectedIds.Contains(p.Id)));
    }

    private static IEnumerable<Place> Order(IEnumerable<Place> places) =>
        places
            .OrderByDescending(p => p.Icon == PlaceIcon.Home)
            .ThenByDescending(p => p.VisitCount)
            .ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase);

    /// <summary>
    /// Loads the places; the section stays hidden while the places feature or the section is switched off or no place is known. Only what changed
    /// is updated, so unchanged tiles keep their instances when the start page appears again (issue #54).
    /// </summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        var settings = _widgets.Current;
        if (!_features.IsEnabled(FeatureNames.Places) || !settings.ShowPlacesSection)
        {
            Show([]);
            IsAvailable = false;
            return;
        }

        var candidates = new List<PlaceTileViewModel>();
        foreach (var place in Select(await _places.GetPlacesAsync(), settings.SelectedPlaceIds))
        {
            var position = new GeoCoordinate(place.Latitude!.Value, place.Longitude!.Value);
            var name = place.Name;
            candidates.Add(new PlaceTileViewModel(
                place,
                () => ShowAsync(position, name),
                [
                    (AppResources.MenuActionShowOnMap, Icons.Map, () => ShowAsync(position, name)),
                    (AppResources.MenuActionDirections, Icons.Directions, () => NavigateAsync(position, name))
                ],
                _menus));
        }

        Layout = settings.PlacesLayout;
        Show(DashboardCollectionReconciler.KeepUnchanged(Places, candidates, (shown, fresh) => shown.ShowsSameAs(fresh)));
        IsAvailable = Places.Count > 0;
    });

    private void Show(IReadOnlyList<PlaceTileViewModel> places)
    {
        DashboardCollectionReconciler.Reconcile(Places, places);
        ArrangeRows();
    }

    /// <inheritdoc />
    protected override void ArrangeRows() =>
        FillWidgetRows(Rows, Places, (chunk, columns) => new PlaceWidgetRow(chunk, columns));

    private Task ShowAsync(GeoCoordinate position, string name) => OpenMapAsync(() => _maps.ShowAsync(position, name));

    private Task NavigateAsync(GeoCoordinate position, string name) => OpenMapAsync(() => _maps.NavigateAsync(position, name));

    private Task OpenMapAsync(Func<Task<bool>> open) => RunSafeAsync(async () =>
    {
        if (!await open())
        {
            ErrorMessage = AppResources.DashboardMapUnavailable;
        }
    });
}
