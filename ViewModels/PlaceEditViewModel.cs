using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Places;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin-tier view model adding or editing a manual place (name, address, position, radius, symbol) or
/// renaming an automatically detected place. Vehicles are edited by <see cref="VehicleEditViewModel"/>.
/// </summary>
public partial class PlaceEditViewModel : AdminViewModelBase, IQueryAttributable
{
    private const string PlaceIdParameter = "placeId";

    private readonly IPlaceService _places;
    private readonly IPlaceGeocoder _geocoder;
    private readonly ICurrentLocationProvider _currentLocation;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private Guid? _placeId;
    private GeoCoordinate? _coordinate;
    private double _radiusMeters = Place.DefaultRadiusMeters;
    private PlaceIcon _icon;
    private bool _isLoaded;
    private bool _isUserAdd;
    private readonly ISettingsService? _settings;

    [ObservableProperty]
    private string title = AppResources.PlaceEditNewTitle;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string address = string.Empty;

    [ObservableProperty]
    private string positionText = AppResources.PlacePositionMissing;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsManual), nameof(IsDetected))]
    private PlaceSource source = PlaceSource.Manual;

    [ObservableProperty]
    private bool canDelete;

    [ObservableProperty]
    private ChoiceGroupViewModel radiusGroup;

    [ObservableProperty]
    private ChoiceGroupViewModel iconGroup;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlaceEditViewModel"/> class.
    /// </summary>
    public PlaceEditViewModel(
        IPlaceService places,
        IPlaceGeocoder geocoder,
        ICurrentLocationProvider currentLocation,
        INavigationService navigation,
        IDialogService dialogs,
        IAdminSessionService adminSession,
        ILogger<PlaceEditViewModel> logger,
        ISettingsService? settings = null)
        : base(adminSession, logger)
    {
        _settings = settings;
        _places = places;
        _geocoder = geocoder;
        _currentLocation = currentLocation;
        _navigation = navigation;
        _dialogs = dialogs;
        radiusGroup = CreateRadiusGroup();
        iconGroup = CreateIconGroup();
    }

    /// <summary>Gets a value indicating whether address, position, radius and symbol can be edited.</summary>
    public bool IsManual => Source == PlaceSource.Manual;

    /// <summary>Gets a value indicating whether an automatically detected place is edited.</summary>
    public bool IsDetected => Source == PlaceSource.AutoDetected;

    /// <summary>Creates the navigation parameters that open a place, or a new manual place for <c>null</c>.</summary>
    public static IDictionary<string, object> CreateParameters(Guid? placeId)
    {
        var parameters = new Dictionary<string, object>();
        if (placeId is { } id)
        {
            parameters[PlaceIdParameter] = id;
        }

        return parameters;
    }

    /// <inheritdoc />
    /// <inheritdoc />
    /// <remarks>A new place added by the user from the places overview is allowed while the admin permits it (issue #77).</remarks>
    protected override bool IsActionAllowed =>
        base.IsActionAllowed
        || (_isUserAdd && _settings is { } settings && PlaceAddPolicy.CanUserAdd(settings.Current.PlaceAddPermission, settings.Current.SimpleView));

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _placeId = query.TryGetValue(PlaceIdParameter, out var value) && value is Guid id ? id : null;
        _isUserAdd = _placeId is null && query.TryGetValue(PlaceAddPolicy.UserAddParameter, out var userAdd) && userAdd is true;
    }

    /// <summary>Loads the place to edit once; returning from a permission dialog keeps the inputs.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAdminAsync(async () =>
    {
        if (_isLoaded)
        {
            return;
        }

        _isLoaded = true;
        if (_placeId is not { } id)
        {
            return;
        }

        var place = await _places.GetPlaceAsync(id);
        if (place is null)
        {
            Logger.LogWarning("Place {PlaceId} not found", id);
            await _navigation.GoBackAsync();
            return;
        }

        Title = AppResources.PlaceEditTitle;
        Source = place.Source;
        Name = place.Name;
        Address = place.Address ?? string.Empty;
        CanDelete = true;
        _radiusMeters = place.RadiusMeters;
        _icon = place.Icon;
        SetCoordinate(place.HasCoordinates ? new GeoCoordinate(place.Latitude!.Value, place.Longitude!.Value) : null);
        RadiusGroup = CreateRadiusGroup();
        IconGroup = CreateIconGroup();
    });

    [RelayCommand]
    private Task SearchAddressAsync() => RunAdminAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(Address))
        {
            return;
        }

        var coordinate = await _geocoder.GeocodeAddressAsync(Address);
        if (coordinate is null)
        {
            ErrorMessage = AppResources.PlaceAddressNotFound;
            return;
        }

        SetCoordinate(coordinate);
    });

    [RelayCommand]
    private Task UseCurrentLocationAsync() => RunAdminAsync(async () =>
    {
        var coordinate = await _currentLocation.GetCurrentLocationAsync();
        if (coordinate is not { } position)
        {
            ErrorMessage = AppResources.PlaceLocationUnavailable;
            return;
        }

        SetCoordinate(position);
        if (string.IsNullOrWhiteSpace(Address)
            && PlaceLabelBuilder.BuildAddress(await _geocoder.ReverseGeocodeAsync(position)) is { } found)
        {
            Address = found;
        }
    });

    [RelayCommand]
    private Task SaveAsync() => RunAdminAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            ErrorMessage = AppResources.PlaceNameRequired;
            return;
        }

        switch (Source)
        {
            case PlaceSource.AutoDetected:
                await _places.RenamePlaceAsync(_placeId!.Value, Name);
                break;
            default:
                if (_coordinate is not { } coordinate)
                {
                    ErrorMessage = AppResources.PlacePositionMissing;
                    return;
                }

                await _places.SaveManualPlaceAsync(new ManualPlaceInput(_placeId, Name, Address, coordinate, _radiusMeters, _icon));
                break;
        }

        await _navigation.GoBackAsync();
    });

    [RelayCommand]
    private Task DeleteAsync() => RunAdminAsync(async () =>
    {
        if (_placeId is not { } id)
        {
            return;
        }

        var confirmed = await _dialogs.ConfirmAsync(
            AppResources.PlaceDeleteConfirmTitle,
            string.Format(AppResources.PlaceDeleteConfirmMessageFormat, Name),
            AppResources.PlaceDeleteButton,
            AppResources.CommonCancel);
        if (!confirmed)
        {
            return;
        }

        await _places.DeletePlaceAsync(id);
        await _navigation.GoBackAsync();
    });

    [RelayCommand]
    private Task CancelAsync() => _navigation.GoBackAsync();

    private void SetCoordinate(GeoCoordinate? coordinate)
    {
        _coordinate = coordinate;
        PositionText = coordinate is { } c
            ? string.Format(AppResources.PlacePositionFormat, c.Latitude, c.Longitude)
            : AppResources.PlacePositionMissing;
    }

    private ChoiceGroupViewModel CreateRadiusGroup() => new(
        AppResources.PlaceRadiusTitle,
        PlaceRadius.Choices.Contains(_radiusMeters) ? _radiusMeters : Place.DefaultRadiusMeters,
        PlaceRadius.Choices.Select(r => new Choice(string.Format(AppResources.PlaceRadiusFormat, r), r)),
        value => _radiusMeters = (double)value);

    private ChoiceGroupViewModel CreateIconGroup() => new(
        AppResources.PlaceIconTitle,
        _icon,
        PlacePresentation.SelectableIcons.Select(i => new Choice(PlacePresentation.GetIconTitle(i), i, PlacePresentation.GetGlyph(i))),
        value => _icon = (PlaceIcon)value);
}
