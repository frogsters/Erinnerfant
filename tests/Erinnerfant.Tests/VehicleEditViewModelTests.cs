using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Places;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class VehicleEditViewModelTests : IAsyncLifetime
{
    private static readonly DateTime Now = new(2026, 12, 11, 10, 0, 0, DateTimeKind.Utc);
    private static readonly BluetoothDeviceInfo Radio = new("VW Radio", "00:11:22:33:44:55");
    private static readonly BluetoothDeviceInfo Mini = new("Mini BT", "AA:BB:CC:DD:EE:FF");

    private readonly TestDatabase _db = new();
    private readonly FakePlaceTrackingService _tracking = new();
    private readonly FakeBluetoothVehicleMonitor _bluetooth = new();
    private readonly FakeLocationPermissionService _permissions = new();
    private readonly FakeAdminSession _session = new();
    private readonly FakeNavigation _navigation = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly PlaceService _places;
    private readonly VehicleEditViewModel _viewModel;

    public VehicleEditViewModelTests()
    {
        _places = new PlaceService(_db.Places, _tracking, new FixedTimeProvider(new DateTimeOffset(Now)), NullLogger<PlaceService>.Instance);
        _viewModel = new VehicleEditViewModel(
            _places, _bluetooth, _permissions, _navigation, _dialogs, _session, NullLogger<VehicleEditViewModel>.Instance);
        _bluetooth.PairedDevices.AddRange([Radio, Mini]);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task NewVehicle_StartsEmptyWithAllPairedDevicesAndNoDeviceSelected()
    {
        _viewModel.Initialize(null);

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.VehicleEditNewTitle, _viewModel.Title);
        Assert.Equal(string.Empty, _viewModel.Name);
        Assert.False(_viewModel.CanDelete);
        var options = _viewModel.BluetoothGroup!.Options;
        Assert.Equal([AppResources.VehicleBluetoothNone, "VW Radio", "Mini BT"], options.Select(o => o.Title));
        Assert.True(options[0].IsSelected);
    }

    [Fact]
    public async Task Save_AddsANewVehicleWithTheChosenDeviceAndGoesBack()
    {
        _viewModel.Initialize(null);
        await _viewModel.LoadCommand.ExecuteAsync(null);
        _viewModel.Name = "  Auto von Anna ";
        _viewModel.BluetoothGroup!.Options.Single(o => o.Title == "Mini BT").SelectCommand.Execute(null);

        await _viewModel.SaveCommand.ExecuteAsync(null);

        var vehicle = Assert.Single(await _places.GetVehiclesAsync());
        Assert.Equal("Auto von Anna", vehicle.Name);
        Assert.Equal(Mini.Address, vehicle.BluetoothDeviceAddress);
        Assert.Equal("Mini BT", vehicle.BluetoothDeviceName);
        Assert.Equal(1, _navigation.BackCount);
        Assert.Null(_viewModel.ErrorMessage);
    }

    [Fact]
    public async Task Save_AddsASecondVehicleBesideTheFirst()
    {
        await _places.SaveVehicleAsync(null, "Golf", Radio);
        _viewModel.Initialize(null);
        await _viewModel.LoadCommand.ExecuteAsync(null);
        _viewModel.Name = "Moped";

        await _viewModel.SaveCommand.ExecuteAsync(null);

        var vehicles = await _places.GetVehiclesAsync();
        Assert.Equal(["Golf", "Moped"], vehicles.Select(v => v.Name));
        Assert.Null(vehicles[1].BluetoothDeviceAddress);
    }

    [Fact]
    public async Task Save_WithoutAName_ShowsAHintAndStoresNothing()
    {
        _viewModel.Initialize(null);
        await _viewModel.LoadCommand.ExecuteAsync(null);
        _viewModel.Name = "   ";

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.PlaceNameRequired, _viewModel.ErrorMessage);
        Assert.Empty(await _places.GetVehiclesAsync());
        Assert.Equal(0, _navigation.BackCount);
    }

    [Fact]
    public async Task EditingAVehicle_ShowsItsValuesAndUpdatesThatVehicleOnly()
    {
        var golf = await _places.SaveVehicleAsync(null, "Golf", Radio);
        var polo = await _places.SaveVehicleAsync(null, "Polo", Mini);
        _viewModel.Initialize(golf.Id);

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.VehicleEditTitle, _viewModel.Title);
        Assert.Equal("Golf", _viewModel.Name);
        Assert.True(_viewModel.CanDelete);
        Assert.Equal("VW Radio", _viewModel.BluetoothGroup!.Options.Single(o => o.IsSelected).Title);

        _viewModel.Name = "Golf GTI";
        _viewModel.BluetoothGroup.Options[0].SelectCommand.Execute(null);
        await _viewModel.SaveCommand.ExecuteAsync(null);

        var vehicles = await _places.GetVehiclesAsync();
        Assert.Equal(2, vehicles.Count);
        var changed = vehicles.Single(v => v.Id == golf.Id);
        Assert.Equal("Golf GTI", changed.Name);
        Assert.Null(changed.BluetoothDeviceAddress);
        Assert.Equal(Mini.Address, vehicles.Single(v => v.Id == polo.Id).BluetoothDeviceAddress);
    }

    [Fact]
    public async Task TheDeviceOfAnotherVehicle_IsNotOffered()
    {
        await _places.SaveVehicleAsync(null, "Golf", Radio);
        _viewModel.Initialize(null);

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.DoesNotContain(_viewModel.BluetoothGroup!.Options, o => o.Title == "VW Radio");
        Assert.Contains(_viewModel.BluetoothGroup.Options, o => o.Title == "Mini BT");
    }

    [Fact]
    public async Task AStoredDevice_StaysSelectableWhileOutOfReach()
    {
        var golf = await _places.SaveVehicleAsync(null, "Golf", Radio);
        _bluetooth.PairedDevices.Clear();
        _viewModel.Initialize(golf.Id);

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal("VW Radio", _viewModel.BluetoothGroup!.Options.Single(o => o.IsSelected).Title);
        Assert.True(_viewModel.HasNoBluetoothDevices);
    }

    [Fact]
    public async Task WithoutBluetoothAccess_OffersToShowThePairedDevices()
    {
        _permissions.HasBluetoothAccess = false;
        _viewModel.Initialize(null);
        await _viewModel.LoadCommand.ExecuteAsync(null);
        Assert.True(_viewModel.ShowBluetoothAccessButton);
        Assert.False(_viewModel.HasNoBluetoothDevices);

        _permissions.HasBluetoothAccess = true;
        await _viewModel.ShowBluetoothDevicesCommand.ExecuteAsync(null);

        Assert.False(_viewModel.ShowBluetoothAccessButton);
    }

    [Fact]
    public async Task Delete_RemovesOnlyThatVehicleAfterConfirmation()
    {
        var golf = await _places.SaveVehicleAsync(null, "Golf", Radio);
        await _places.SaveVehicleAsync(null, "Polo", Mini);
        _viewModel.Initialize(golf.Id);
        await _viewModel.LoadCommand.ExecuteAsync(null);

        _dialogs.ConfirmResult = false;
        await _viewModel.DeleteCommand.ExecuteAsync(null);
        Assert.Equal(2, (await _places.GetVehiclesAsync()).Count);

        _dialogs.ConfirmResult = true;
        await _viewModel.DeleteCommand.ExecuteAsync(null);

        Assert.Equal("Polo", Assert.Single(await _places.GetVehiclesAsync()).Name);
        Assert.Equal(1, _navigation.BackCount);
    }

    [Fact]
    public async Task UnknownVehicle_GoesBack()
    {
        _viewModel.Initialize(Guid.NewGuid());

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(1, _navigation.BackCount);
    }

    [Fact]
    public async Task Load_RunsOnlyOnceSoReturningFromAPermissionDialogKeepsTheInput()
    {
        _viewModel.Initialize(null);
        await _viewModel.LoadCommand.ExecuteAsync(null);
        _viewModel.Name = "Typed";

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal("Typed", _viewModel.Name);
    }

    [Fact]
    public async Task LockedAdminTier_RefusesEveryAction()
    {
        _session.IsAdminUnlocked = false;
        _viewModel.Initialize(null);
        await _viewModel.LoadCommand.ExecuteAsync(null);
        _viewModel.Name = "Golf";

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Empty(await _places.GetVehiclesAsync());
        Assert.Equal(0, _navigation.BackCount);
    }

    [Fact]
    public async Task Cancel_GoesBackWithoutSaving()
    {
        _viewModel.Initialize(null);
        await _viewModel.LoadCommand.ExecuteAsync(null);
        _viewModel.Name = "Golf";

        await _viewModel.CancelCommand.ExecuteAsync(null);

        Assert.Equal(1, _navigation.BackCount);
        Assert.Empty(await _places.GetVehiclesAsync());
    }

    [Fact]
    public void CreateParameters_CarryTheVehicleIdOnlyForExistingVehicles()
    {
        var id = Guid.NewGuid();

        Assert.Empty(VehicleEditViewModel.CreateParameters(null));
        Assert.Equal(id, VehicleEditViewModel.CreateParameters(id)["vehicleId"]);
    }
}
