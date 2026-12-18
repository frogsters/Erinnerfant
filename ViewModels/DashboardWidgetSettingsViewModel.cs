using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Places;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the start page settings (issues #29, #11, #23, #42): which contacts and places the start page shows.
/// Contacts are chosen in a search overlay because an address book can hold hundreds of them; how many widgets stand
/// side by side follows the text size. Switches show or hide the phone tile and the sections of open lists and places (issues #29, #98). The page belongs to the admin tier.
/// </summary>
public partial class DashboardWidgetSettingsViewModel : AdminViewModelBase
{
    private readonly IDashboardWidgetSettingsService _widgets;
    private readonly IContactService _contacts;
    private readonly IContactFavoritesService _favorites;
    private readonly IPlaceService _places;
    private readonly IFeatureFlagService _features;

    [ObservableProperty]
    private bool isContactsAvailable;

    [ObservableProperty]
    private bool isPlacesAvailable;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAddContacts))]
    private bool hasNoContacts;

    [ObservableProperty]
    private bool hasNoPlaces;

    [ObservableProperty]
    private bool showPhoneTile;

    [ObservableProperty]
    private bool isAppointmentsAvailable;

    [ObservableProperty]
    private bool showAppointmentsWidget;

    [ObservableProperty]
    private bool isListsAvailable;

    [ObservableProperty]
    private bool showListsSection = true;

    [ObservableProperty]
    private bool showPlacesSection = true;

    [ObservableProperty]
    private bool showGalleryWidget = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedContacts))]
    private bool hasNoSelectedContacts = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardWidgetSettingsViewModel"/> class.
    /// </summary>
    public DashboardWidgetSettingsViewModel(
        IDashboardWidgetSettingsService widgets,
        IContactService contacts,
        IContactFavoritesService favorites,
        IPlaceService places,
        IFeatureFlagService features,
        IAdminSessionService adminSession,
        ILogger<DashboardWidgetSettingsViewModel> logger)
        : base(adminSession, logger)
    {
        _widgets = widgets;
        _contacts = contacts;
        _favorites = favorites;
        _places = places;
        _features = features;
    }

    /// <summary>Gets the search overlay in which contacts are added to the start page.</summary>
    public DashboardContactPickerViewModel ContactPicker { get; } = new();

    /// <summary>Gets the contacts chosen for the start page, ordered by name.</summary>
    public ObservableCollection<ContactPickerItemViewModel> SelectedContacts { get; } = new();

    /// <summary>Gets a value indicating whether at least one contact is chosen.</summary>
    public bool HasSelectedContacts => !HasNoSelectedContacts;

    /// <summary>Gets a value indicating whether the contacts of the address book can be searched.</summary>
    public bool CanAddContacts => !HasNoContacts;

    /// <summary>Gets the places with a known position that can be chosen for the start page.</summary>
    public ObservableCollection<DashboardWidgetOptionViewModel> PlaceOptions { get; } = new();

    /// <summary>Reads the contacts, places and feature states again; called whenever the page appears.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        IsContactsAvailable = _features.IsEnabled(FeatureNames.Contacts);
        if (IsContactsAvailable)
        {
            // The favorites are the chosen contacts (issue #119); an update first turns the former automatic choice into them.
            await _favorites.EnsureMigratedAsync();
        }

        var current = _widgets.Current;
        ShowPhoneTile = current.ShowPhoneTile;
        ShowAppointmentsWidget = current.ShowAppointmentsWidget;
        ShowListsSection = current.ShowListsSection;
        ShowPlacesSection = current.ShowPlacesSection;
        ShowGalleryWidget = current.ShowGalleryWidget;
        IsPlacesAvailable = _features.IsEnabled(FeatureNames.Places);
        IsListsAvailable = _features.IsEnabled(FeatureNames.Lists);
        IsAppointmentsAvailable = _features.IsEnabled(FeatureNames.Appointments);

        var contacts = IsContactsAvailable ? await LoadContactsAsync(current.SelectedContactIds) : [];
        ContactPicker.SetContacts(contacts);
        HasNoContacts = IsContactsAvailable && contacts.Count == 0;
        RefreshSelectedContacts(contacts);

        PlaceOptions.Clear();
        if (IsPlacesAvailable)
        {
            var places = (await _places.GetPlacesAsync())
                .Where(DashboardPlacesViewModel.IsCandidate)
                .OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase);
            foreach (var place in places)
            {
                PlaceOptions.Add(new(place.Id, place.Name, place.Address ?? string.Empty, current.SelectedPlaceIds.Contains(place.Id), SavePlaceSelection));
            }
        }

        HasNoPlaces = IsPlacesAvailable && PlaceOptions.Count == 0;
    });

    /// <summary>Removes every favorite, so the start page shows no contact until new favorites are chosen (issue #119).</summary>
    [RelayCommand]
    private void ResetContactSelection()
    {
        foreach (var contact in SelectedContacts.ToList())
        {
            contact.IsSelected = false;
        }

        SelectedContacts.Clear();
        HasNoSelectedContacts = true;
        SaveContactSelection();
    }

    /// <summary>Clears the chosen places, so the start page shows home and the most visited ones automatically again.</summary>
    [RelayCommand]
    private void ResetPlaceSelection()
    {
        foreach (var option in PlaceOptions)
        {
            option.SetSilently(false);
        }

        SavePlaceSelection();
    }

    private static HashSet<Guid> Chosen(IEnumerable<DashboardWidgetOptionViewModel> options) =>
        options.Where(o => o.IsSelected).Select(o => o.Id).ToHashSet();

    private async Task<IReadOnlyList<ContactPickerItemViewModel>> LoadContactsAsync(IReadOnlySet<Guid> selected)
    {
        var numbers = (await _contacts.GetAllPhoneNumbersAsync()).ToLookup(p => p.ContactId, p => p.Number);
        return (await _contacts.GetContactsAsync())
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .Select(contact =>
            {
                var contactNumbers = numbers[contact.Id].ToList();
                var group = contact.Group is null ? string.Empty : ContactPresentation.GetGroupTitle(contact.Group);
                var detail = string.Join(" · ", new[] { group, contactNumbers.FirstOrDefault() ?? string.Empty }.Where(part => part.Length > 0));
                return new ContactPickerItemViewModel(
                    contact.Id,
                    contact.DisplayName,
                    detail,
                    ContactPickerSearch.BuildSearchText(contact.DisplayName, group, contactNumbers),
                    ContactPickerSearch.BuildPhoneDigits(contactNumbers),
                    selected.Contains(contact.Id),
                    ToggleContact);
            })
            .ToList();
    }

    private void ToggleContact(ContactPickerItemViewModel contact)
    {
        contact.IsSelected = !contact.IsSelected;
        RefreshSelectedContacts(ContactPicker.AllContacts);
        SaveContactSelection();
    }

    private void RefreshSelectedContacts(IEnumerable<ContactPickerItemViewModel> contacts)
    {
        SelectedContacts.Clear();
        foreach (var contact in contacts.Where(c => c.IsSelected))
        {
            SelectedContacts.Add(contact);
        }

        HasNoSelectedContacts = SelectedContacts.Count == 0;
    }

    partial void OnShowPhoneTileChanged(bool value)
    {
        if (value != _widgets.Current.ShowPhoneTile)
        {
            Save(s => s with { ShowPhoneTile = value });
        }
    }

    partial void OnShowAppointmentsWidgetChanged(bool value)
    {
        if (value != _widgets.Current.ShowAppointmentsWidget)
        {
            Save(s => s with { ShowAppointmentsWidget = value });
        }
    }

    partial void OnShowListsSectionChanged(bool value)
    {
        if (value != _widgets.Current.ShowListsSection)
        {
            Save(s => s with { ShowListsSection = value });
        }
    }

    partial void OnShowPlacesSectionChanged(bool value)
    {
        if (value != _widgets.Current.ShowPlacesSection)
        {
            Save(s => s with { ShowPlacesSection = value });
        }
    }

    partial void OnShowGalleryWidgetChanged(bool value)
    {
        if (value != _widgets.Current.ShowGalleryWidget)
        {
            Save(s => s with { ShowGalleryWidget = value });
        }
    }

    private void SaveContactSelection() => Save(s => s with { SelectedContactIds = SelectedContacts.Select(c => c.Id).ToHashSet() });

    private void SavePlaceSelection() => Save(s => s with { SelectedPlaceIds = Chosen(PlaceOptions) });

    private void Save(Func<DashboardWidgetSettings, DashboardWidgetSettings> change)
    {
        if (!AdminSession.IsAdminUnlocked)
        {
            Logger.LogWarning("Saving the start page settings refused: admin tier is locked");
            return;
        }

        try
        {
            ErrorMessage = null;
            _widgets.Save(change(_widgets.Current));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Saving the start page settings failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }
}
