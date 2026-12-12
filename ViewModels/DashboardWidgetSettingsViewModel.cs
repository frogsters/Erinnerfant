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
/// View model of the start page settings (issues #29, #11, #23): which contacts and places the start page shows and
/// whether contacts, places and open lists appear as a list or as a grid. The page belongs to the admin tier.
/// </summary>
public partial class DashboardWidgetSettingsViewModel : AdminViewModelBase
{
    private readonly IDashboardWidgetSettingsService _widgets;
    private readonly IContactService _contacts;
    private readonly IPlaceService _places;
    private readonly IFeatureFlagService _features;

    [ObservableProperty]
    private bool isContactsAvailable;

    [ObservableProperty]
    private bool isPlacesAvailable;

    [ObservableProperty]
    private bool isListsAvailable;

    [ObservableProperty]
    private bool hasNoContacts;

    [ObservableProperty]
    private bool hasNoPlaces;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardWidgetSettingsViewModel"/> class.
    /// </summary>
    public DashboardWidgetSettingsViewModel(
        IDashboardWidgetSettingsService widgets,
        IContactService contacts,
        IPlaceService places,
        IFeatureFlagService features,
        IAdminSessionService adminSession,
        ILogger<DashboardWidgetSettingsViewModel> logger)
        : base(adminSession, logger)
    {
        _widgets = widgets;
        _contacts = contacts;
        _places = places;
        _features = features;
        var current = widgets.Current;
        ContactsLayoutGroup = LayoutGroup(AppResources.DashboardWidgetContactsLayoutTitle, current.ContactsLayout, l => s => s with { ContactsLayout = l });
        PlacesLayoutGroup = LayoutGroup(AppResources.DashboardWidgetPlacesLayoutTitle, current.PlacesLayout, l => s => s with { PlacesLayout = l });
        ListsLayoutGroup = LayoutGroup(AppResources.DashboardWidgetListsLayoutTitle, current.ListsLayout, l => s => s with { ListsLayout = l });
    }

    /// <summary>Gets the choice between list and grid for the contacts.</summary>
    public ChoiceGroupViewModel ContactsLayoutGroup { get; }

    /// <summary>Gets the choice between list and grid for the places.</summary>
    public ChoiceGroupViewModel PlacesLayoutGroup { get; }

    /// <summary>Gets the choice between list and grid for the open lists.</summary>
    public ChoiceGroupViewModel ListsLayoutGroup { get; }

    /// <summary>Gets the active contacts that can be chosen for the start page.</summary>
    public ObservableCollection<DashboardWidgetOptionViewModel> ContactOptions { get; } = new();

    /// <summary>Gets the places with a known position that can be chosen for the start page.</summary>
    public ObservableCollection<DashboardWidgetOptionViewModel> PlaceOptions { get; } = new();

    /// <summary>Reads the contacts, places and feature states again; called whenever the page appears.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        IsContactsAvailable = _features.IsEnabled(FeatureNames.Contacts);
        IsPlacesAvailable = _features.IsEnabled(FeatureNames.Places);
        IsListsAvailable = _features.IsEnabled(FeatureNames.Lists);
        var current = _widgets.Current;

        ContactOptions.Clear();
        if (IsContactsAvailable)
        {
            var contacts = (await _contacts.GetContactsAsync())
                .Where(c => c.IsActive)
                .OrderBy(c => c.DisplayName, StringComparer.CurrentCultureIgnoreCase);
            foreach (var contact in contacts)
            {
                var detail = contact.Group is null ? string.Empty : ContactPresentation.GetGroupTitle(contact.Group);
                ContactOptions.Add(new(contact.Id, contact.DisplayName, detail, current.SelectedContactIds.Contains(contact.Id), SaveContactSelection));
            }
        }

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

        HasNoContacts = IsContactsAvailable && ContactOptions.Count == 0;
        HasNoPlaces = IsPlacesAvailable && PlaceOptions.Count == 0;
    });

    /// <summary>Clears the chosen contacts, so the start page shows the most important ones automatically again.</summary>
    [RelayCommand]
    private void ResetContactSelection()
    {
        foreach (var option in ContactOptions)
        {
            option.SetSilently(false);
        }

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

    private void SaveContactSelection() => Save(s => s with { SelectedContactIds = Chosen(ContactOptions) });

    private void SavePlaceSelection() => Save(s => s with { SelectedPlaceIds = Chosen(PlaceOptions) });

    private ChoiceGroupViewModel LayoutGroup(
        string title,
        DashboardWidgetLayout selected,
        Func<DashboardWidgetLayout, Func<DashboardWidgetSettings, DashboardWidgetSettings>> change) => new(
        title,
        selected,
        [
            new Choice(AppResources.DashboardWidgetLayoutList, DashboardWidgetLayout.List),
            new Choice(AppResources.DashboardWidgetLayoutGrid, DashboardWidgetLayout.Grid)
        ],
        value => Save(change((DashboardWidgetLayout)value)));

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
