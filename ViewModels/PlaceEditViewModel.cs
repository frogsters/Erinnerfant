using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Places;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin-tier view model adding or editing a manual place (name, address, position, radius, symbol),
/// renaming an automatically detected place or setting up the vehicle with its Bluetooth device.
/// </summary>
public partial class PlaceEditViewModel : AdminViewModelBase, IQueryAttributable
{
    private const string PlaceIdParameter = "placeId";
    private const string VehicleParameter = "vehicle";

    private readonly IPlaceService _places;
    private readonly IPlaceGeocoder _geocoder;
    private readonly ICurrentLocationProvider _currentLocation;
    private readonly IBluetoothVehicleMonitor _bluetooth;
    private readonly ILocationPermissionService _permissions;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private Guid? _placeId;
    private bool _isVehicleRequested;
    private GeoCoordinate? _coordinate;
    private double _radiusMeters = Place.DefaultRadiusMeters;
    private PlaceIcon _icon;
    private IReadOnlyList<BluetoothDeviceInfo> _devices = [];
    private BluetoothDeviceInfo? _device;
    private bool _isLoaded;

    [ObservableProperty]
    private string title = AppResources.PlaceEditNewTitle;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string address = string.Empty;

    [ObservableProperty]
    private string positionText = AppResources.PlacePositionMissing;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsManual), nameof(IsDetected), nameof(IsVehicle), nameof(NamePlaceholder))]
    private PlaceSource source = PlaceSource.Manual;

    [ObservableProperty]
    private bool canDelete;

    [ObservableProperty]
    private ChoiceGroupViewModel radiusGroup;

    [ObservableProperty]
    private ChoiceGroupViewModel iconGroup;

    [ObservableProperty]
    private ChoiceGroupViewModel? bluetoothGroup;

    [ObservableProperty]
    private bool showBluetoothAccessButton;

    [ObservableProperty]
    private bool hasNoBluetoothDevices;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlaceEditViewModel"/> class.
    /// </summary>
    public PlaceEditViewModel(
        IPlaceService places,
        IPlaceGeocoder geocoder,
        ICurrentLocationProvider currentLocation,
        IBluetoothVehicleMonitor bluetooth,
        ILocationPermissionService permissions,
        INavigationService navigation,
        IDialogService dialogs,
        IAdminSessionService adminSession,
        ILogger<PlaceEditViewModel> logger)
        : base(adminSession, logger)
    {
        _places = places;
        _geocoder = geocoder;
        _currentLocation = currentLocation;
        _bluetooth = bluetooth;
        _permissions = permissions;
        _navigation = navigation;
        _dialogs = dialogs;
        radiusGroup = CreateRadiusGroup();
        iconGroup = CreateIconGroup();
    }

    /// <summary>Gets a value indicating whether address, position, radius and symbol can be edited.</summary>
    public bool IsManual => Source == PlaceSource.Manual;

    /// <summary>Gets a value indicating whether an automatically detected place is edited.</summary>
    public bool IsDetected => Source == PlaceSource.AutoDetected;

    /// <summary>Gets a value indicating whether the vehicle is edited.</summary>
    public bool IsVehicle => Source == PlaceSource.Vehicle;

    /// <summary>Gets the placeholder of the name input.</summary>
    public string NamePlaceholder => IsVehicle ? AppResources.VehicleNamePlaceholder : AppResources.PlaceNamePlaceholder;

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

    /// <summary>Creates the navigation parameters that open the vehicle, new or existing.</summary>
    public static IDictionary<string, object> CreateVehicleParameters() =>
        new Dictionary<string, object> { [VehicleParameter] = true };

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _placeId = query.TryGetValue(PlaceIdParameter, out var value) && value is Guid id ? id : null;
        _isVehicleRequested = query.TryGetValue(VehicleParameter, out var vehicle) && vehicle is true;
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
        if (_isVehicleRequested)
        {
            await LoadVehicleAsync(await _places.GetVehicleAsync());
            return;
        }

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
    private Task ShowBluetoothDevicesAsync() => RunAdminAsync(async () =>
    {
        await _permissions.RequestBluetoothAsync();
        await LoadBluetoothDevicesAsync();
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
            case PlaceSource.Vehicle:
                await _places.SaveVehicleAsync(Name, _device);
                break;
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
        var id = IsVehicle ? (await _places.GetVehicleAsync())?.Id : _placeId;
        if (id is null)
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

        await _places.DeletePlaceAsync(id.Value);
        await _navigation.GoBackAsync();
    });

    [RelayCommand]
    private Task CancelAsync() => _navigation.GoBackAsync();

    private async Task LoadVehicleAsync(Place? vehicle)
    {
        Title = AppResources.PlaceEditVehicleTitle;
        Source = PlaceSource.Vehicle;
        Name = vehicle?.Name ?? AppResources.VehicleDefaultName;
        CanDelete = vehicle is not null;
        _device = vehicle?.BluetoothDeviceAddress is { } address
            ? new BluetoothDeviceInfo(vehicle.BluetoothDeviceName ?? address, address)
            : null;
        await LoadBluetoothDevicesAsync();
    }

    private async Task LoadBluetoothDevicesAsync()
    {
        ShowBluetoothAccessButton = _bluetooth.IsSupported && !_permissions.HasBluetoothAccess;
        _devices = await _bluetooth.GetPairedDevicesAsync();
        HasNoBluetoothDevices = _bluetooth.IsSupported && !ShowBluetoothAccessButton && _devices.Count == 0;

        // Keep a stored device selectable even while it is out of reach or the list is not accessible.
        var devices = _device is { } stored && _devices.All(d => d.Address != stored.Address)
            ? _devices.Append(stored).ToList()
            : _devices;
        var choices = devices.Select(d => new Choice(d.Name, d.Address, Icons.Bluetooth))
            .Prepend(new Choice(AppResources.VehicleBluetoothNone, string.Empty, Icons.Car));
        BluetoothGroup = new ChoiceGroupViewModel(
            AppResources.VehicleBluetoothTitle,
            _device?.Address ?? string.Empty,
            choices,
            value => _device = devices.FirstOrDefault(d => d.Address == (string)value),
            AppResources.VehicleBluetoothHint);
    }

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
