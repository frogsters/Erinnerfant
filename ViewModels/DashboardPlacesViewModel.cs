using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Places;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The place tiles on the start page (issue #29): the home first, then the most visited places with a known position.
/// </summary>
public sealed partial class DashboardPlacesViewModel : ViewModelBase
{
    /// <summary>Most place tiles shown on the start page.</summary>
    public const int MaxPlaces = 4;

    private readonly IPlaceService _places;
    private readonly IFeatureFlagService _features;
    private readonly IMapLauncher _maps;
    private readonly AnchoredMenuCoordinator _menus;

    [ObservableProperty]
    private bool isAvailable;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardPlacesViewModel"/> class.
    /// </summary>
    public DashboardPlacesViewModel(
        IPlaceService places,
        IFeatureFlagService features,
        IMapLauncher maps,
        AnchoredMenuCoordinator menus,
        ILogger<DashboardPlacesViewModel> logger)
        : base(logger)
    {
        _places = places;
        _features = features;
        _maps = maps;
        _menus = menus;
    }

    /// <summary>Gets the place tiles shown.</summary>
    public ObservableCollection<PlaceTileViewModel> Places { get; } = new();

    /// <summary>Orders places for the start page: home first, then by visits, then by name; vehicles are left out.</summary>
    public static IEnumerable<Place> Select(IEnumerable<Place> places) =>
        places
            .Where(p => p.HasCoordinates && p.Icon != PlaceIcon.Car)
            .OrderByDescending(p => p.Icon == PlaceIcon.Home)
            .ThenByDescending(p => p.VisitCount)
            .ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
            .Take(MaxPlaces);

    /// <summary>Loads the places; the section stays hidden while the places feature is off or no place is known.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        Places.Clear();
        if (!_features.IsEnabled(FeatureNames.Places))
        {
            IsAvailable = false;
            return;
        }

        foreach (var place in Select(await _places.GetPlacesAsync()))
        {
            var position = new GeoCoordinate(place.Latitude!.Value, place.Longitude!.Value);
            var name = place.Name;
            Places.Add(new PlaceTileViewModel(
                place,
                () => ShowAsync(position, name),
                [
                    (AppResources.MenuActionShowOnMap, Icons.Map, () => ShowAsync(position, name)),
                    (AppResources.MenuActionDirections, Icons.Directions, () => NavigateAsync(position, name))
                ],
                _menus));
        }

        IsAvailable = Places.Count > 0;
    });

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
