using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The contact widgets on the start page (issue #29): photo or initials, name and the last call, as a list or as a
/// grid of three round avatars. Without a choice in the settings the most important people are shown automatically.
/// </summary>
public sealed partial class DashboardContactsViewModel : DashboardWidgetSectionViewModel
{
    /// <summary>Most contacts shown by the automatic choice.</summary>
    public const int MaxContacts = 6;

    /// <summary>Columns of the grid layout; six contacts fill two rows.</summary>
    public const int ContactGridColumns = 3;

    private readonly IContactService _contacts;
    private readonly IFeatureFlagService _features;
    private readonly IPhoneCallLauncher _phone;
    private readonly INavigationService _navigation;
    private readonly AnchoredMenuCoordinator _menus;
    private readonly IDashboardWidgetSettingsService _widgets;
    private readonly TimeProvider _time;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardContactsViewModel"/> class.
    /// </summary>
    public DashboardContactsViewModel(
        IContactService contacts,
        IFeatureFlagService features,
        IPhoneCallLauncher phone,
        INavigationService navigation,
        AnchoredMenuCoordinator menus,
        IDashboardWidgetSettingsService widgets,
        TimeProvider time,
        ILogger<DashboardContactsViewModel> logger)
        : base(logger)
    {
        _contacts = contacts;
        _features = features;
        _phone = phone;
        _navigation = navigation;
        _menus = menus;
        _widgets = widgets;
        _time = time;
    }

    /// <summary>Gets the contacts shown.</summary>
    public ObservableCollection<ContactAvatarViewModel> Contacts { get; } = new();

    /// <summary>Gets the <see cref="Contacts"/> in rows of two for the grid layout.</summary>
    public ObservableCollection<ContactWidgetRow> Rows { get; } = new();

    /// <summary>Automatic choice for the start page: hearts, then stars, then the most recently called, then by name.</summary>
    public static IEnumerable<SocialContact> Select(IEnumerable<SocialContact> contacts) =>
        Order(contacts.Where(c => c.IsActive)).Take(MaxContacts);

    /// <summary>
    /// Contacts for the start page: the active contacts chosen in the settings in the order of <see cref="Select(IEnumerable{SocialContact})"/>,
    /// or the automatic choice while nobody is chosen.
    /// </summary>
    public static IEnumerable<SocialContact> Select(IEnumerable<SocialContact> contacts, IReadOnlySet<Guid> selectedIds)
    {
        ArgumentNullException.ThrowIfNull(selectedIds);

        // Decision: a manual choice is deliberately not capped by MaxContacts, so a contact the caregiver switched on
        // is never silently hidden; only the automatic fallback needs the cap to stay compact.
        return selectedIds.Count == 0
            ? Select(contacts)
            : Order(contacts.Where(c => c.IsActive && selectedIds.Contains(c.Id)));
    }

    private static IEnumerable<SocialContact> Order(IEnumerable<SocialContact> contacts) =>
        contacts
            .OrderByDescending(c => c.Importance == ContactImportance.Heart)
            .ThenByDescending(c => c.Importance == ContactImportance.Star)
            .ThenByDescending(c => c.LastCalledAtUtc ?? DateTime.MinValue)
            .ThenBy(c => c.DisplayName, StringComparer.CurrentCultureIgnoreCase);

    /// <summary>Loads the contacts; the section stays hidden while the contacts feature is off or no contact exists.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        Contacts.Clear();
        Rows.Clear();
        if (!_features.IsEnabled(FeatureNames.Contacts))
        {
            IsAvailable = false;
            return;
        }

        var settings = _widgets.Current;
        Layout = settings.ContactsLayout;
        var now = _time.GetUtcNow();
        var callLogAvailable = _features.IsEnabled(FeatureNames.CallLog);
        foreach (var contact in Select(await _contacts.GetContactsAsync(), settings.SelectedContactIds))
        {
            var id = contact.Id;
            var actions = new List<(string, string, Func<Task>)>
            {
                (AppResources.MenuActionCall, Icons.Call, () => CallContactAsync(id))
            };
            if (callLogAvailable)
            {
                actions.Add((AppResources.MenuActionRecentCalls, Icons.History, () => _navigation.GoToAsync(Routes.CallLog)));
            }

            var lastCall = ContactPresentation.GetLastCallText(contact.LastCalledAtUtc, now, _time.LocalTimeZone);
            Contacts.Add(new ContactAvatarViewModel(contact, lastCall, () => CallContactAsync(id), actions, _menus));
        }

        FillGridRows();
        IsAvailable = Contacts.Count > 0;
    });

    private void FillGridRows()
    {
        Rows.Clear();
        foreach (var chunk in Contacts.Chunk(ContactGridColumns))
        {
            Rows.Add(new ContactWidgetRow(
                chunk[0],
                chunk.Length > 1 ? chunk[1] : null,
                chunk.Length > 2 ? chunk[2] : null));
        }
    }

    private Task CallContactAsync(Guid id) => RunSafeAsync(async () =>
    {
        var details = await _contacts.GetContactAsync(id);
        var number = details?.PhoneNumbers.Select(p => p.Number).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n));
        if (number is null)
        {
            ErrorMessage = AppResources.DashboardContactNoNumber;
            return;
        }

        await _phone.CallAsync(number);
    });
}
