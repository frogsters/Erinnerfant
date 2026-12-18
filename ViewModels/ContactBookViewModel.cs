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
    private bool _hasLoaded;
    private int _reloadVersion;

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

    /// <summary>
    /// Gets all rows of the page in display order, for the virtualized list (issue #146): hints, group headings, contact
    /// tiles, and the other contacts if the admin allows them.
    /// </summary>
    public ObservableCollection<ContactBookRowViewModel> Rows { get; } = new();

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

    /// <summary>
    /// Reads the contacts when the page appears. The address book is only read again if nothing was read yet in this
    /// process; changes made in the app empty that cache themselves (issue #146).
    /// </summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(() => ReloadAsync(refresh: false));

    [RelayCommand]
    private Task GrantAccessAsync() => RunSafeAsync(async () =>
    {
        await _book.RequestReadAccessAsync();
        await ReloadAsync(refresh: false);
    });

    [RelayCommand]
    private Task AddAsync() => CanEdit
        ? _navigation.PushAsync(Routes.PhoneContactEdit, PhoneContactEditViewModel.CreateParameters(null))
        : Task.CompletedTask;

    partial void OnSearchTextChanged(string value) => Show();

    private async Task ReloadAsync(bool refresh)
    {
        var ui = SynchronizationContext.Current;
        var version = ++_reloadVersion;
        var settings = _settings.Current;
        ShowOthers = settings.ShowOtherContacts;
        CanEdit = settings.AllowContactEditing && _book.CanEdit;
        NeedsPermission = ShowOthers && _book.IsAddressBookSupported && !_book.HasReadAccess;
        IsLoading = true;
        try
        {
            if (!_hasLoaded)
            {
                // The Erinnerfant contacts come from the database and show at once, before the address book is read.
                var stored = await _book.GetStoredAsync().ConfigureAwait(false);
                var storedView = await Task.Run(() => BuildView(stored, SearchText)).ConfigureAwait(false);
                await ResumeOnAsync(ui).ConfigureAwait(false);
                if (version == _reloadVersion && !_hasLoaded)
                {
                    Apply(storedView);
                }
            }

            var contents = await _book.GetAsync(ShowOthers, refresh).ConfigureAwait(false);
            var view = await Task.Run(() => BuildView(contents, SearchText)).ConfigureAwait(false);
            await ResumeOnAsync(ui).ConfigureAwait(false);
            if (version != _reloadVersion)
            {
                return;
            }

            _contents = contents;
            _hasLoaded = true;
            Apply(view);
        }
        finally
        {
            await ResumeOnAsync(ui).ConfigureAwait(false);
            if (version == _reloadVersion)
            {
                IsLoading = false;
            }
        }
    }

    private void Show() => Apply(BuildView(_contents, SearchText));

    /// <summary>Filters and formats the contents for the current search, off the UI thread.</summary>
    private ContactBookView BuildView(ContactBookContents contents, string query)
    {
        var sections = new List<ContactBookSectionViewModel>();
        foreach (var group in contents.Groups)
        {
            var found = ContactPickerSearch.Find(group.Entries, query, Math.Max(1, group.Entries.Count)).Contacts;
            if (found.Count > 0)
            {
                sections.Add(new ContactBookSectionViewModel(ContactPresentation.GetGroupTitle(group.Group), found.Select(CreateItem).ToList()));
            }
        }

        var others = ContactPickerSearch.Find(contents.Others, query, MaxOtherResults);
        var otherItems = others.Contacts.Select(CreateItem).ToList();

        var isSearching = !string.IsNullOrWhiteSpace(query);
        return new ContactBookView(
            sections,
            otherItems,
            others.HasMore,
            !isSearching && contents.Groups.Count == 0,
            !isSearching && ShowOthers && !NeedsPermission && contents.Others.Count == 0,
            isSearching && sections.Count == 0 && otherItems.Count == 0);
    }

    /// <summary>Puts a prepared view into the bound collections; runs on the UI thread.</summary>
    private void Apply(ContactBookView view)
    {
        Sections.Clear();
        foreach (var section in view.Sections)
        {
            Sections.Add(section);
        }

        Others.Clear();
        foreach (var item in view.Others)
        {
            Others.Add(item);
        }

        HasMoreOthers = view.HasMoreOthers;
        HasNoAppContacts = view.HasNoAppContacts;
        HasNoOtherContacts = view.HasNoOtherContacts;
        HasNoMatches = view.HasNoMatches;
        UpdateRows(view);
    }

    /// <summary>Builds the flat list of rows and applies only the differences, so unchanged tiles keep their views.</summary>
    private void UpdateRows(ContactBookView view)
    {
        var rows = new List<ContactBookRowViewModel>();
        if (HasNoAppContacts)
        {
            rows.Add(ContactBookRowViewModel.Message(AppResources.ContactBookEmpty));
        }

        if (HasNoMatches)
        {
            rows.Add(ContactBookRowViewModel.Message(AppResources.ContactBookNoMatches));
        }

        foreach (var section in view.Sections)
        {
            rows.Add(ContactBookRowViewModel.Header(section.Title));
            rows.AddRange(section.Items.Select(ContactBookRowViewModel.Contact));
        }

        if (ShowOthers)
        {
            rows.Add(ContactBookRowViewModel.Header(AppResources.ContactBookOthersTitle));
            if (NeedsPermission)
            {
                rows.Add(ContactBookRowViewModel.Permission());
            }

            if (HasNoOtherContacts)
            {
                rows.Add(ContactBookRowViewModel.Message(AppResources.ContactBookOthersEmpty));
            }

            rows.AddRange(view.Others.Select(ContactBookRowViewModel.Contact));
            if (HasMoreOthers)
            {
                rows.Add(ContactBookRowViewModel.Message(AppResources.ContactBookMoreResults));
            }
        }

        var index = 0;
        while (index < rows.Count)
        {
            if (index < Rows.Count && SameRow(Rows[index], rows[index]))
            {
                index++;
                continue;
            }

            var existing = -1;
            for (var j = index + 1; j < Rows.Count && j < index + 20; j++)
            {
                if (SameRow(Rows[j], rows[index]))
                {
                    existing = j;
                    break;
                }
            }

            if (existing >= 0)
            {
                while (Rows.Count > index && !SameRow(Rows[index], rows[index]))
                {
                    Rows.RemoveAt(index);
                }
            }
            else
            {
                Rows.Insert(index, rows[index]);
            }

            index++;
        }

        while (Rows.Count > rows.Count)
        {
            Rows.RemoveAt(Rows.Count - 1);
        }
    }

    /// <summary>Rows are the same if they show the same contact, or the same kind and text.</summary>
    private static bool SameRow(ContactBookRowViewModel left, ContactBookRowViewModel right) =>
        left.Kind == right.Kind
        && left.Text == right.Text
        && (left.Item is null && right.Item is null
            || left.Item is { } a && right.Item is { } b
            && a.Entry.DeviceContactId == b.Entry.DeviceContactId
            && a.Title == b.Title
            && a.Detail == b.Detail
            && a.PhotoUri == b.PhotoUri
            && a.CanEdit == b.CanEdit);

    /// <summary>Continues on <paramref name="context"/> if the work left it.</summary>
    private static Task ResumeOnAsync(SynchronizationContext? context)
    {
        if (context is null || context == SynchronizationContext.Current)
        {
            return Task.CompletedTask;
        }

        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        context.Post(_ => completion.SetResult(), null);
        return completion.Task;
    }

    private sealed record ContactBookView(
        IReadOnlyList<ContactBookSectionViewModel> Sections,
        IReadOnlyList<ContactBookItemViewModel> Others,
        bool HasMoreOthers,
        bool HasNoAppContacts,
        bool HasNoOtherContacts,
        bool HasNoMatches);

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
