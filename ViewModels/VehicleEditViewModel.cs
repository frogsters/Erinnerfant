using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Places;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin-tier view model adding or editing one vehicle of the household: its display name and the
/// Bluetooth device whose connection starts a trip in it.
/// </summary>
public partial class VehicleEditViewModel : AdminViewModelBase
{
    /// <summary>Name of the navigation parameter that carries the id of the vehicle to edit.</summary>
    internal const string VehicleIdParameter = "vehicleId";

    private readonly IPlaceService _places;
    private readonly IBluetoothVehicleMonitor _bluetooth;
    private readonly ILocationPermissionService _permissions;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private Guid? _vehicleId;
    private bool _isLoaded;
    private IReadOnlySet<string> _devicesOfOtherVehicles = new HashSet<string>();
    private IReadOnlyList<BluetoothDeviceInfo> _pairedDevices = [];
    private BluetoothDeviceInfo? _device;

    [ObservableProperty]
    private string title = AppResources.VehicleEditNewTitle;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private bool canDelete;

    [ObservableProperty]
    private ChoiceGroupViewModel? bluetoothGroup;

    [ObservableProperty]
    private bool showBluetoothAccessButton;

    [ObservableProperty]
    private bool hasNoBluetoothDevices;

    /// <summary>
    /// Initializes a new instance of the <see cref="VehicleEditViewModel"/> class.
    /// </summary>
    public VehicleEditViewModel(
        IPlaceService places,
        IBluetoothVehicleMonitor bluetooth,
        ILocationPermissionService permissions,
        INavigationService navigation,
        IDialogService dialogs,
        IAdminSessionService adminSession,
        ILogger<VehicleEditViewModel> logger)
        : base(adminSession, logger)
    {
        _places = places;
        _bluetooth = bluetooth;
        _permissions = permissions;
        _navigation = navigation;
        _dialogs = dialogs;
    }

    /// <summary>Creates the navigation parameters that open a vehicle, or a new vehicle for <c>null</c>.</summary>
    public static IDictionary<string, object> CreateParameters(Guid? vehicleId)
    {
        var parameters = new Dictionary<string, object>();
        if (vehicleId is { } id)
        {
            parameters[VehicleIdParameter] = id;
        }

        return parameters;
    }

    /// <summary>Selects the vehicle to edit before <see cref="LoadCommand"/> runs; <c>null</c> adds a new one.</summary>
    public void Initialize(Guid? vehicleId) => _vehicleId = vehicleId;

    /// <summary>Loads the vehicle once; returning from a permission dialog keeps the inputs.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAdminAsync(async () =>
    {
        if (_isLoaded)
        {
            return;
        }

        _isLoaded = true;
        var vehicles = await _places.GetVehiclesAsync();
        _devicesOfOtherVehicles = vehicles
            .Where(v => v.Id != _vehicleId && !string.IsNullOrEmpty(v.BluetoothDeviceAddress))
            .Select(v => v.BluetoothDeviceAddress!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (_vehicleId is { } id)
        {
            var vehicle = vehicles.FirstOrDefault(v => v.Id == id);
            if (vehicle is null)
            {
                Logger.LogWarning("Vehicle {VehicleId} not found", id);
                await _navigation.GoBackAsync();
                return;
            }

            Title = AppResources.VehicleEditTitle;
            Name = vehicle.Name;
            CanDelete = true;
            _device = vehicle.BluetoothDeviceAddress is { } address
                ? new BluetoothDeviceInfo(vehicle.BluetoothDeviceName ?? address, address)
                : null;
        }

        await LoadBluetoothDevicesAsync();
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

        await _places.SaveVehicleAsync(_vehicleId, Name, _device);
        await _navigation.GoBackAsync();
    });

    [RelayCommand]
    private Task DeleteAsync() => RunAdminAsync(async () =>
    {
        if (_vehicleId is not { } id)
        {
            return;
        }

        var confirmed = await _dialogs.ConfirmAsync(
            AppResources.VehicleDeleteConfirmTitle,
            string.Format(AppResources.VehicleDeleteConfirmMessageFormat, Name),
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

    private async Task LoadBluetoothDevicesAsync()
    {
        ShowBluetoothAccessButton = _bluetooth.IsSupported && !_permissions.HasBluetoothAccess;
        _pairedDevices = await _bluetooth.GetPairedDevicesAsync();
        HasNoBluetoothDevices = _bluetooth.IsSupported && !ShowBluetoothAccessButton && _pairedDevices.Count == 0;

        // A device belongs to one vehicle only; the stored one stays selectable even while it is out of reach.
        var devices = _pairedDevices.Where(d => !_devicesOfOtherVehicles.Contains(d.Address)).ToList();
        if (_device is { } stored && devices.All(d => !VehicleMatcher.IsSameDevice(d.Address, stored.Address)))
        {
            devices.Add(stored);
        }

        var choices = devices.Select(d => new Choice(d.Name, d.Address, Icons.Bluetooth))
            .Prepend(new Choice(AppResources.VehicleBluetoothNone, string.Empty, Icons.Car));
        BluetoothGroup = new ChoiceGroupViewModel(
            AppResources.VehicleBluetoothTitle,
            _device?.Address ?? string.Empty,
            choices,
            value => _device = devices.FirstOrDefault(d => d.Address == (string)value),
            AppResources.VehicleBluetoothHint);
    }
}
