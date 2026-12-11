using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin-tier view model of the contact groups page: the address book sync with its permission, the
/// contacts per social group and a search for contacts without a group.
/// </summary>
public partial class ContactsViewModel : AdminViewModelBase
{
    private readonly IContactService _contacts;
    private readonly IContactSyncService _sync;
    private readonly IContactPermissionService _permissions;
    private readonly INavigationService _navigation;
    private IReadOnlyList<SocialContact> _ungrouped = [];
    private bool _hasSynced;

    [ObservableProperty]
    private IReadOnlyList<ContactGroupSectionViewModel> sections = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoUngroupedContacts))]
    private IReadOnlyList<ContactCardViewModel> ungroupedContacts = [];

    [ObservableProperty]
    private bool hasMoreUngroupedContacts;

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSyncStatus))]
    private string? syncStatus;

    [ObservableProperty]
    private bool isSyncSupported = true;

    [ObservableProperty]
    private bool showPermissionButton;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactsViewModel"/> class.
    /// </summary>
    public ContactsViewModel(
        IContactService contacts,
        IContactSyncService sync,
        IContactPermissionService permissions,
        INavigationService navigation,
        IAdminSessionService adminSession,
        ILogger<ContactsViewModel> logger)
        : base(adminSession, logger)
    {
        _contacts = contacts;
        _sync = sync;
        _permissions = permissions;
        _navigation = navigation;
    }

    /// <summary>Gets a value indicating whether no contact without group matches the search.</summary>
    public bool HasNoUngroupedContacts => UngroupedContacts.Count == 0;

    /// <summary>Gets a value indicating whether the result of the last sync is shown.</summary>
    public bool HasSyncStatus => !string.IsNullOrEmpty(SyncStatus);

    /// <summary>Loads the contacts; the first time the page opens with access, the address book is synced first.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAdminAsync(async () =>
    {
        UpdateSyncState();
        if (!_hasSynced && _sync.HasAccess)
        {
            await SyncCoreAsync();
        }

        await LoadContactsAsync();
    });

    [RelayCommand]
    private Task SyncAsync() => RunAdminAsync(async () =>
    {
        await SyncCoreAsync();
        await LoadContactsAsync();
    });

    [RelayCommand]
    private Task GrantPermissionAsync() => RunAdminAsync(async () =>
    {
        if (!await _permissions.RequestAccessAsync())
        {
            UpdateSyncState();
            ErrorMessage = AppResources.ContactsPermissionDenied;
            return;
        }

        await SyncCoreAsync();
        await LoadContactsAsync();
    });

    partial void OnSearchTextChanged(string value) => ApplySearch();

    private async Task SyncCoreAsync()
    {
        _hasSynced = true;
        var result = await _sync.SyncAsync();
        SyncStatus = result switch
        {
            { Status: ContactSyncStatus.Completed, Added: 0, Updated: 0, Deactivated: 0, Reactivated: 0 } => AppResources.ContactsSyncUpToDate,
            { Status: ContactSyncStatus.Completed } => string.Format(
                AppResources.ContactsSyncResultFormat, result.Added, result.Updated, result.Deactivated, result.Reactivated),
            { Status: ContactSyncStatus.NoAccess } => AppResources.ContactsPermissionDenied,
            { Status: ContactSyncStatus.Unsupported } => AppResources.ContactsSyncUnsupported,
            _ => null
        };
        UpdateSyncState();
    }

    private void UpdateSyncState()
    {
        IsSyncSupported = _sync.IsSupported;
        ShowPermissionButton = _sync.IsSupported && !_sync.HasAccess;
        if (!_sync.IsSupported)
        {
            SyncStatus = AppResources.ContactsSyncUnsupported;
        }
    }

    private async Task LoadContactsAsync()
    {
        var contacts = await _contacts.GetContactsAsync();
        Sections = ContactPresentation.Groups
            .Select(group => new ContactGroupSectionViewModel(
                ContactPresentation.GetGroupTitle(group),
                contacts.Where(c => c.Group == group).Select(CreateCard).ToList()))
            .ToList();
        _ungrouped = contacts.Where(c => c.Group is null).ToList();
        ApplySearch();
    }

    private void ApplySearch()
    {
        var result = ContactSearch.Find(_ungrouped, SearchText);
        UngroupedContacts = result.Contacts.Select(CreateCard).ToList();
        HasMoreUngroupedContacts = result.HasMore;
    }

    private ContactCardViewModel CreateCard(SocialContact contact) => new(contact, OpenAsync);

    private Task OpenAsync(ContactCardViewModel card) =>
        _navigation.PushAsync(Routes.ContactEdit, ContactEditViewModel.CreateParameters(card.Id));
}
