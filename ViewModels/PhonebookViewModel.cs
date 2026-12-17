using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Phone;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Phonebook of the phone page (issue #97): the contacts of the address book with a phone number, searchable by name and number,
/// with a call button each. Contacts are created, edited and deleted without the admin PIN.
/// </summary>
public sealed partial class PhonebookViewModel : ViewModelBase
{
    /// <summary>Maximum number of contacts listed at once; a search narrows longer lists.</summary>
    public const int MaxResults = 200;

    private readonly IPhonebookService _phonebook;
    private readonly IPhoneCallLauncher _launcher;
    private readonly IDialogService _dialogs;
    private readonly INavigationService _navigation;
    private readonly IPhoneNumberFormatter _formatter;
    private readonly IUiDispatcher _dispatcher;
    private IReadOnlyList<PhonebookEntry> _all = [];
    private bool _isActive;

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private bool hasMore;

    [ObservableProperty]
    private bool needsPermission;

    [ObservableProperty]
    private bool isEmpty;

    [ObservableProperty]
    private bool hasNoMatches;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhonebookViewModel"/> class.
    /// </summary>
    public PhonebookViewModel(
        IPhonebookService phonebook,
        IPhoneCallLauncher launcher,
        IDialogService dialogs,
        INavigationService navigation,
        IPhoneNumberFormatter formatter,
        IUiDispatcher dispatcher,
        ILogger<PhonebookViewModel> logger)
        : base(logger)
    {
        _phonebook = phonebook;
        _launcher = launcher;
        _dialogs = dialogs;
        _navigation = navigation;
        _formatter = formatter;
        _dispatcher = dispatcher;
    }

    /// <summary>Gets a value indicating whether the device has an address book.</summary>
    public bool IsSupported => _phonebook.IsSupported;

    /// <summary>Gets a value indicating whether contacts can be created and edited.</summary>
    public bool CanEdit => _phonebook.CanEdit;

    /// <summary>Gets the contacts shown.</summary>
    public ObservableCollection<PhonebookItemViewModel> Entries { get; } = new();

    /// <summary>Starts following changes of the phonebook.</summary>
    public void Activate()
    {
        if (_isActive)
        {
            return;
        }

        _isActive = true;
        _phonebook.Changed += OnPhonebookChanged;
    }

    /// <summary>Stops following changes of the phonebook.</summary>
    public void Deactivate()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _phonebook.Changed -= OnPhonebookChanged;
    }

    /// <summary>Reads the address book again, as contacts may have been changed in other apps.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(() => ReloadAsync(refresh: true));

    [RelayCommand]
    private Task GrantAccessAsync() => RunSafeAsync(async () =>
    {
        await _phonebook.RequestReadAccessAsync();
        await ReloadAsync(refresh: true);
    });

    [RelayCommand]
    private Task AddAsync() =>
        _navigation.PushAsync(Routes.PhoneContactEdit, PhoneContactEditViewModel.CreateParameters(null));

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    private async Task ReloadAsync(bool refresh)
    {
        NeedsPermission = IsSupported && !_phonebook.HasReadAccess;
        _all = IsSupported && !NeedsPermission ? await _phonebook.GetEntriesAsync(refresh) : [];
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var result = ContactPickerSearch.Find(_all, SearchText, MaxResults);
        Entries.Clear();
        foreach (var entry in result.Contacts)
        {
            Entries.Add(new PhonebookItemViewModel(entry, Describe(entry), CallAsync, OpenAsync));
        }

        HasMore = result.HasMore;
        IsEmpty = IsSupported && !NeedsPermission && _all.Count == 0;
        HasNoMatches = _all.Count > 0 && Entries.Count == 0;
    }

    private string Describe(PhonebookEntry entry) => entry.PhoneNumbers.Count switch
    {
        0 => string.Empty,
        1 => _formatter.Format(entry.PhoneNumbers[0]),
        var count => string.Format(AppResources.PhonebookNumbersFormat, count)
    };

    /// <summary>Calls the only number of the contact, or the one the user picks from several.</summary>
    private Task CallAsync(PhonebookItemViewModel item) => RunSafeAsync(async () =>
    {
        var numbers = item.Entry.PhoneNumbers;
        var number = numbers.Count == 1 ? numbers[0] : await ChooseNumberAsync(numbers);
        if (number is null)
        {
            return;
        }

        if (!await _launcher.CallAsync(number))
        {
            ErrorMessage = AppResources.DialpadCallFailed;
        }
    });

    private async Task<string?> ChooseNumberAsync(IReadOnlyList<string> numbers)
    {
        if (numbers.Count == 0)
        {
            return null;
        }

        var options = numbers.Select(_formatter.Format).ToList();
        var choice = await _dialogs.ChooseAsync(AppResources.PhonebookChooseNumberTitle, AppResources.CommonCancel, options);
        var index = choice is null ? -1 : options.IndexOf(choice);
        return index >= 0 ? numbers[index] : null;
    }

    private Task OpenAsync(PhonebookItemViewModel item) => CanEdit
        ? _navigation.PushAsync(Routes.PhoneContactEdit, PhoneContactEditViewModel.CreateParameters(item.Entry.Id))
        : Task.CompletedTask;

    private void OnPhonebookChanged(object? sender, EventArgs e) =>
        _dispatcher.Post(() =>
        {
            if (_isActive)
            {
                _ = RunSafeAsync(() => ReloadAsync(refresh: false), nameof(OnPhonebookChanged));
            }
        });
}
