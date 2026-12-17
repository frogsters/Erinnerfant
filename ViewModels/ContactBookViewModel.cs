using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Phone;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The contacts page of the user (issue #119), in the normal and the kiosk mode: the Erinnerfant contacts as tiles by group, below
/// them the other address book entries if the admin allows them, and adding, changing and deleting while the admin allows it.
/// The search covers the groups and the other contacts together.
/// </summary>
public sealed partial class ContactBookViewModel : ViewModelBase
{
    /// <summary>Most other contacts listed at once; the search finds the rest.</summary>
    public const int MaxOtherResults = 200;

    private readonly IContactBookService _book;
    private readonly ISettingsService _settings;
    private readonly IPhoneCallLauncher _launcher;
    private readonly IDialogService _dialogs;
    private readonly INavigationService _navigation;
    private readonly IPhoneNumberFormatter _formatter;
    private readonly IUiDispatcher _dispatcher;
    private ContactBookContents _contents = ContactBookContents.Empty;
    private bool _isActive;

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAdd))]
    private bool canEdit;

    [ObservableProperty]
    private bool showOthers;

    [ObservableProperty]
    private bool needsPermission;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private bool hasNoAppContacts;

    [ObservableProperty]
    private bool hasNoOtherContacts;

    [ObservableProperty]
    private bool hasMoreOthers;

    [ObservableProperty]
    private bool hasNoMatches;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactBookViewModel"/> class.
    /// </summary>
    public ContactBookViewModel(
        IContactBookService book,
        ISettingsService settings,
        IPhoneCallLauncher launcher,
        IDialogService dialogs,
        INavigationService navigation,
        IPhoneNumberFormatter formatter,
        IUiDispatcher dispatcher,
        ILogger<ContactBookViewModel> logger)
        : base(logger)
    {
        _book = book;
        _settings = settings;
        _launcher = launcher;
        _dialogs = dialogs;
        _navigation = navigation;
        _formatter = formatter;
        _dispatcher = dispatcher;
    }

    /// <summary>Gets the groups with their tiles.</summary>
    public ObservableCollection<ContactBookSectionViewModel> Sections { get; } = new();

    /// <summary>Gets the tiles of the other address book entries.</summary>
    public ObservableCollection<ContactBookItemViewModel> Others { get; } = new();

    /// <summary>Gets a value indicating whether the add button is shown.</summary>
    public bool CanAdd => CanEdit;

    /// <summary>Follows changes of the contacts and of the admin switches until <see cref="Deactivate"/>.</summary>
    public void Activate()
    {
        if (_isActive)
        {
            return;
        }

        _isActive = true;
        _book.Changed += OnContactsChanged;
        _settings.Changed += OnSettingsChanged;
    }

    /// <summary>Stops following changes.</summary>
    public void Deactivate()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _book.Changed -= OnContactsChanged;
        _settings.Changed -= OnSettingsChanged;
    }

    /// <summary>Reads the contacts, the address book again included.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(() => ReloadAsync(refresh: true));

    [RelayCommand]
    private Task GrantAccessAsync() => RunSafeAsync(async () =>
    {
        await _book.RequestReadAccessAsync();
        await ReloadAsync(refresh: true);
    });

    [RelayCommand]
    private Task AddAsync() => CanEdit
        ? _navigation.PushAsync(Routes.PhoneContactEdit, PhoneContactEditViewModel.CreateParameters(null))
        : Task.CompletedTask;

    partial void OnSearchTextChanged(string value) => Show();

    private async Task ReloadAsync(bool refresh)
    {
        var settings = _settings.Current;
        ShowOthers = settings.ShowOtherContacts;
        CanEdit = settings.AllowContactEditing && _book.CanEdit;
        NeedsPermission = ShowOthers && _book.IsAddressBookSupported && !_book.HasReadAccess;
        IsLoading = true;
        try
        {
            _contents = await _book.GetAsync(ShowOthers, refresh);
        }
        finally
        {
            IsLoading = false;
        }

        Show();
    }

    private void Show()
    {
        var query = SearchText;
        Sections.Clear();
        foreach (var group in _contents.Groups)
        {
            var found = ContactPickerSearch.Find(group.Entries, query, Math.Max(1, group.Entries.Count)).Contacts;
            if (found.Count > 0)
            {
                Sections.Add(new ContactBookSectionViewModel(ContactPresentation.GetGroupTitle(group.Group), found.Select(CreateItem).ToList()));
            }
        }

        var others = ContactPickerSearch.Find(_contents.Others, query, MaxOtherResults);
        Others.Clear();
        foreach (var entry in others.Contacts)
        {
            Others.Add(CreateItem(entry));
        }

        var isSearching = !string.IsNullOrWhiteSpace(query);
        HasMoreOthers = others.HasMore;
        HasNoAppContacts = !isSearching && _contents.Groups.Count == 0;
        HasNoOtherContacts = !isSearching && ShowOthers && !NeedsPermission && _contents.Others.Count == 0;
        HasNoMatches = isSearching && Sections.Count == 0 && Others.Count == 0;
    }

    private ContactBookItemViewModel CreateItem(ContactBookEntry entry)
    {
        var numbers = entry.PhoneNumbers;
        var title = entry.HasName || numbers.Count == 0 ? entry.DisplayName : _formatter.Format(numbers[0]);
        var detail = numbers.Count switch
        {
            0 => AppResources.DashboardContactNoNumber,
            1 => entry.HasName ? _formatter.Format(numbers[0]) : string.Empty,
            var count => string.Format(AppResources.PhonebookNumbersFormat, count)
        };
        return new ContactBookItemViewModel(entry, title, detail, CanEdit, CallAsync, EditAsync);
    }

    /// <summary>Calls the only number of the contact, or the one the user picks from several.</summary>
    private Task CallAsync(ContactBookItemViewModel item) => RunSafeAsync(async () =>
    {
        var numbers = item.Entry.PhoneNumbers;
        if (numbers.Count == 0)
        {
            ErrorMessage = AppResources.DashboardContactNoNumber;
            return;
        }

        var number = numbers.Count == 1 ? numbers[0] : await ChooseNumberAsync(numbers);
        if (number is not null && !await _launcher.CallAsync(number))
        {
            ErrorMessage = AppResources.DialpadCallFailed;
        }
    });

    private async Task<string?> ChooseNumberAsync(IReadOnlyList<string> numbers)
    {
        var options = numbers.Select(_formatter.Format).ToList();
        var choice = await _dialogs.ChooseAsync(AppResources.PhonebookChooseNumberTitle, AppResources.CommonCancel, options);
        var index = choice is null ? -1 : options.IndexOf(choice);
        return index >= 0 ? numbers[index] : null;
    }

    private Task EditAsync(ContactBookItemViewModel item) => CanEdit
        ? _navigation.PushAsync(Routes.PhoneContactEdit, PhoneContactEditViewModel.CreateParameters(item.Entry.DeviceContactId))
        : Task.CompletedTask;

    private void OnContactsChanged(object? sender, EventArgs e) => ReloadWhileActive(refresh: false);

    private void OnSettingsChanged(object? sender, AppSettings e) => ReloadWhileActive(refresh: false);

    private void ReloadWhileActive(bool refresh) =>
        _dispatcher.Post(() =>
        {
            if (_isActive)
            {
                _ = RunSafeAsync(() => ReloadAsync(refresh), nameof(ReloadWhileActive));
            }
        });
}
