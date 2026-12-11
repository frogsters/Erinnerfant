using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The contacts on the start page (issue #29): the most important people as round avatars without a surrounding box,
/// marked contacts first, then the most recently called.
/// </summary>
public sealed partial class DashboardContactsViewModel : ViewModelBase
{
    /// <summary>Most contacts shown on the start page.</summary>
    public const int MaxContacts = 6;

    private readonly IContactService _contacts;
    private readonly IFeatureFlagService _features;
    private readonly IPhoneCallLauncher _phone;
    private readonly INavigationService _navigation;
    private readonly AnchoredMenuCoordinator _menus;

    [ObservableProperty]
    private bool isAvailable;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardContactsViewModel"/> class.
    /// </summary>
    public DashboardContactsViewModel(
        IContactService contacts,
        IFeatureFlagService features,
        IPhoneCallLauncher phone,
        INavigationService navigation,
        AnchoredMenuCoordinator menus,
        ILogger<DashboardContactsViewModel> logger)
        : base(logger)
    {
        _contacts = contacts;
        _features = features;
        _phone = phone;
        _navigation = navigation;
        _menus = menus;
    }

    /// <summary>Gets the contacts shown.</summary>
    public ObservableCollection<ContactAvatarViewModel> Contacts { get; } = new();

    /// <summary>Orders contacts for the start page: hearts, then stars, then the most recently called, then by name.</summary>
    public static IEnumerable<SocialContact> Select(IEnumerable<SocialContact> contacts) =>
        contacts
            .Where(c => c.IsActive)
            .OrderByDescending(c => c.Importance == ContactImportance.Heart)
            .ThenByDescending(c => c.Importance == ContactImportance.Star)
            .ThenByDescending(c => c.LastCalledAtUtc ?? DateTime.MinValue)
            .ThenBy(c => c.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .Take(MaxContacts);

    /// <summary>Loads the contacts; the section stays hidden while the contacts feature is off or no contact exists.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        Contacts.Clear();
        if (!_features.IsEnabled(FeatureNames.Contacts))
        {
            IsAvailable = false;
            return;
        }

        var callLogAvailable = _features.IsEnabled(FeatureNames.CallLog);
        foreach (var contact in Select(await _contacts.GetContactsAsync()))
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

            Contacts.Add(new ContactAvatarViewModel(contact, () => CallContactAsync(id), actions, _menus));
        }

        IsAvailable = Contacts.Count > 0;
    });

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
