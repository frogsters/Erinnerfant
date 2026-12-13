using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Places;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin-tier view model of the places page: the tracking switch with its permission flow, the raw data
/// retention, suggested places to keep, rename or delete, the stored places and the vehicles.
/// </summary>
public partial class PlacesViewModel : AdminViewModelBase
{
    private readonly IPlaceService _places;
    private readonly IPlaceTrackingService _tracking;
    private readonly ILocationPermissionService _permissions;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TrackingButtonText))]
    private bool isTrackingEnabled;

    [ObservableProperty]
    private bool isTrackingSupported = true;

    [ObservableProperty]
    private ChoiceGroupViewModel retentionGroup;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoSuggestions))]
    private IReadOnlyList<PlaceCardViewModel> suggestions = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoPlaces))]
    private IReadOnlyList<PlaceCardViewModel> savedPlaces = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoVehicles))]
    private IReadOnlyList<PlaceCardViewModel> vehicles = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="PlacesViewModel"/> class.
    /// </summary>
    public PlacesViewModel(
        IPlaceService places,
        IPlaceTrackingService tracking,
        ILocationPermissionService permissions,
        TrackingIndicatorViewModel indicator,
        INavigationService navigation,
        IDialogService dialogs,
        IAdminSessionService adminSession,
        ILogger<PlacesViewModel> logger,
        ISettingsService? settings = null)
        : base(adminSession, logger)
    {
        if (settings is not null)
        {
            AddPermissionGroup = new ChoiceGroupViewModel(
                AppResources.PlacesAddPermissionTitle,
                settings.Current.PlaceAddPermission,
                [
                    new Choice(AppResources.PlacesAddPermissionAutomatic, PlaceAddPermission.Automatic),
                    new Choice(AppResources.PlacesAddPermissionAllowed, PlaceAddPermission.Allowed),
                    new Choice(AppResources.PlacesAddPermissionBlocked, PlaceAddPermission.Blocked)
                ],
                value => _ = RunAdminAsync(
                    () =>
                    {
                        settings.Save(settings.Current with { PlaceAddPermission = (PlaceAddPermission)value });
                        return Task.CompletedTask;
                    },
                    nameof(PlaceAddPermission)),
                AppResources.PlacesAddPermissionHint);
        }

        _places = places;
        _tracking = tracking;
        _permissions = permissions;
        _navigation = navigation;
        _dialogs = dialogs;
        Indicator = indicator;
        Indicator.PropertyChanged += (_, _) => OnPropertyChanged(nameof(ShowPermissionButton));
        retentionGroup = CreateRetentionGroup(RawDataRetentionPolicy.Default);
    }

    /// <summary>Gets whether the user may add new places on the places overview (issue #77); <c>null</c> without settings.</summary>
    public ChoiceGroupViewModel? AddPermissionGroup { get; }

    /// <summary>Gets the tracking indicator shown at the top of the page.</summary>
    public TrackingIndicatorViewModel Indicator { get; }

    /// <summary>Gets the caption of the tracking switch.</summary>
    public string TrackingButtonText => IsTrackingEnabled ? AppResources.PlacesTrackingSwitchOff : AppResources.PlacesTrackingSwitchOn;

    /// <summary>Gets a value indicating whether the tracking is switched on but waits for the location permission.</summary>
    public bool ShowPermissionButton => Indicator.Status.State == TrackingState.PermissionMissing;

    /// <summary>Gets a value indicating whether there is no suggestion to decide on.</summary>
    public bool HasNoSuggestions => Suggestions.Count == 0;

    /// <summary>Gets a value indicating whether no place is stored yet.</summary>
    public bool HasNoPlaces => SavedPlaces.Count == 0;

    /// <summary>Gets a value indicating whether no vehicle is set up yet.</summary>
    public bool HasNoVehicles => Vehicles.Count == 0;

    /// <summary>Loads the settings, suggestions, places and the vehicle.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAdminAsync(async () =>
    {
        var settings = await _tracking.GetSettingsAsync();
        IsTrackingEnabled = settings.IsTrackingEnabled;
        IsTrackingSupported = _tracking.IsSupported;
        RetentionGroup = CreateRetentionGroup(RawDataRetentionPolicy.Normalize(settings.Retention));
        await LoadPlacesAsync();
    });

    [RelayCommand]
    private Task ToggleTrackingAsync() => RunAdminAsync(async () =>
    {
        if (IsTrackingEnabled)
        {
            await _tracking.SetTrackingEnabledAsync(false);
            IsTrackingEnabled = false;
            return;
        }

        await RequestPermissionsAsync();
        await _tracking.SetTrackingEnabledAsync(true);
        IsTrackingEnabled = true;
    });

    [RelayCommand]
    private Task GrantPermissionAsync() => RunAdminAsync(async () =>
    {
        await RequestPermissionsAsync();
        await _tracking.SyncTrackingAsync();
    });

    [RelayCommand]
    private Task AddPlaceAsync() => _navigation.PushAsync(Routes.PlaceEdit, PlaceEditViewModel.CreateParameters(null));

    [RelayCommand]
    private Task AddVehicleAsync() => _navigation.PushAsync(Routes.VehicleEdit, VehicleEditViewModel.CreateParameters(null));

    /// <summary>
    /// Asks for location while in use first and, after explaining why, for background location, as Android 11+
    /// requires. A refusal is shown as a hint; the tracking then stays paused.
    /// </summary>
    private async Task RequestPermissionsAsync()
    {
        var state = _permissions.GetState();
        if (state == LocationPermissionState.Denied)
        {
            state = await _permissions.RequestForegroundAsync();
            if (state == LocationPermissionState.Denied)
            {
                ErrorMessage = AppResources.PlacesForegroundDenied;
                return;
            }
        }

        if (state == LocationPermissionState.Always)
        {
            return;
        }

        var explained = await _dialogs.ConfirmAsync(
            AppResources.PlacesBackgroundRationaleTitle,
            AppResources.PlacesBackgroundRationaleMessage,
            AppResources.PlacesBackgroundRationaleAccept,
            AppResources.CommonCancel);
        if (!explained || await _permissions.RequestBackgroundAsync() != LocationPermissionState.Always)
        {
            ErrorMessage = AppResources.PlacesBackgroundDenied;
        }
    }

    private async Task LoadPlacesAsync()
    {
        Suggestions = (await _places.GetSuggestionsAsync()).Select(CreateCard).ToList();
        SavedPlaces = (await _places.GetPlacesAsync()).Select(CreateCard).ToList();
        Vehicles = (await _places.GetVehiclesAsync()).Select(vehicle => CreateCard(vehicle, OpenVehicleAsync)).ToList();
    }

    private PlaceCardViewModel CreateCard(Place place) => CreateCard(place, OpenAsync);

    private PlaceCardViewModel CreateCard(Place place, Func<PlaceCardViewModel, Task> open) =>
        new(place, open, KeepAsync, RenameAsync, DeleteAsync);

    private Task OpenAsync(PlaceCardViewModel card) =>
        _navigation.PushAsync(Routes.PlaceEdit, PlaceEditViewModel.CreateParameters(card.Id));

    private Task OpenVehicleAsync(PlaceCardViewModel card) =>
        _navigation.PushAsync(Routes.VehicleEdit, VehicleEditViewModel.CreateParameters(card.Id));

    private Task KeepAsync(PlaceCardViewModel card) => RunAdminAsync(async () =>
    {
        await _places.KeepSuggestionAsync(card.Id);
        await LoadPlacesAsync();
    });

    private Task RenameAsync(PlaceCardViewModel card) => RunAdminAsync(async () =>
    {
        var name = await _dialogs.PromptAsync(
            AppResources.PlaceRenameTitle,
            AppResources.PlaceRenameMessage,
            AppResources.PlaceSaveButton,
            AppResources.CommonCancel,
            card.Name);
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        await _places.RenamePlaceAsync(card.Id, name);
        await LoadPlacesAsync();
    });

    private Task DeleteAsync(PlaceCardViewModel card) => RunAdminAsync(async () =>
    {
        var confirmed = await _dialogs.ConfirmAsync(
            AppResources.PlaceDeleteSuggestionTitle,
            string.Format(AppResources.PlaceDeleteSuggestionMessageFormat, card.Name),
            AppResources.PlaceDeleteButton,
            AppResources.CommonCancel);
        if (!confirmed)
        {
            return;
        }

        await _places.DeletePlaceAsync(card.Id);
        await LoadPlacesAsync();
    });

    private ChoiceGroupViewModel CreateRetentionGroup(RawDataRetention selected) => new(
        AppResources.PlacesRetentionTitle,
        selected,
        RawDataRetentionPolicy.Choices.Select(r => new Choice(string.Format(AppResources.RetentionMonthsFormat, (int)r), r)),
        value => _ = RunAdminAsync(() => _tracking.SetRetentionAsync((RawDataRetention)value), nameof(RawDataRetention)),
        AppResources.PlacesRetentionHint);
}
