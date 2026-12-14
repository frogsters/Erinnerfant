using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Apps;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Diary;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Theming;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The contact widgets on the start page (issue #29): photo or initials, name and the last call, as a list or as a
/// grid of round avatars, two per row or one per row for large text. Without a choice in the settings the most important people are shown automatically.
/// If the admin switched it on (issue #98), a phone tile closes the section, except in the kiosk mode.
/// </summary>
public sealed partial class DashboardContactsViewModel : DashboardWidgetSectionViewModel
{
    /// <summary>Most contacts shown by the automatic choice.</summary>
    public const int MaxContacts = 6;

    /// <summary>Columns of the grid layout for the default text size.</summary>
    public const int DefaultContactGridColumns = 4;

    private readonly IContactService _contacts;
    private readonly IContactCacheService _contactCache;
    private readonly IFeatureFlagService _features;
    private readonly IPhoneCallLauncher _phone;
    private readonly IDeviceDialerLauncher _dialer;
    private readonly IExternalAppPolicy _policy;
    private readonly INavigationService _navigation;
    private readonly WidgetActionMenuViewModel _menus;
    private readonly IDashboardWidgetSettingsService _widgets;
    private readonly TimeProvider _time;
    private readonly IUiDispatcher _dispatcher;
    private bool _followsPolicy;
    private bool _isLoaded;
    private IReadOnlyList<SocialContact> _stored = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardContactsViewModel"/> class.
    /// </summary>
    public DashboardContactsViewModel(
        IContactService contacts,
        IContactCacheService contactCache,
        IFeatureFlagService features,
        IPhoneCallLauncher phone,
        INavigationService navigation,
        WidgetActionMenuViewModel menus,
        IDashboardWidgetSettingsService widgets,
        TimeProvider time,
        IDeviceDialerLauncher dialer,
        IExternalAppPolicy policy,
        ISettingsService settings,
        IUiDispatcher dispatcher,
        ILogger<DashboardContactsViewModel> logger)
        : base(logger, settings, dispatcher, ResponsiveGridColumns.Contacts)
    {
        _contacts = contacts;
        _contactCache = contactCache;
        _features = features;
        _phone = phone;
        _dialer = dialer;
        _policy = policy;
        _navigation = navigation;
        _menus = menus;
        _widgets = widgets;
        _time = time;
        _dispatcher = dispatcher;
    }

    /// <summary>Gets the contacts shown.</summary>
    public ObservableCollection<ContactAvatarViewModel> Contacts { get; } = new();

    /// <summary>Gets the <see cref="Contacts"/> in rows of two, or of one for large text, for the grid layout.</summary>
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

    /// <summary>Gets the columns of the grid layout for the current text size.</summary>
    public int ContactGridColumns => GridColumnCount;

    /// <summary>Reads the text size again and follows later changes of the text size and the kiosk mode until <see cref="Deactivate"/>.</summary>
    public override void Activate()
    {
        base.Activate();
        if (_followsPolicy)
        {
            return;
        }

        _followsPolicy = true;
        _policy.Changed += OnPolicyChanged;
    }

    /// <summary>Stops following changes of the text size and the kiosk mode.</summary>
    public override void Deactivate()
    {
        base.Deactivate();
        if (!_followsPolicy)
        {
            return;
        }

        _followsPolicy = false;
        _policy.Changed -= OnPolicyChanged;
    }

    /// <inheritdoc />
    protected override void ArrangeRows() => FillGridRows();

    /// <summary>
    /// Loads the contacts; the section stays hidden while the contacts feature is off or no contact exists. The page reloads
    /// on every appearance, so the shown contacts and rows are only updated where something changed (issue #54): unchanged
    /// tiles keep their instances and are not rebuilt. Cached contacts are shown at once and refreshed in the background
    /// (issue #55), which only updates the section if anything changed.
    /// </summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        if (!_features.IsEnabled(FeatureNames.Contacts))
        {
            _isLoaded = false;
            Show([]);
            IsAvailable = false;
            return;
        }

        _isLoaded = true;
        var cached = _contactCache.Current;
        ShowContacts((cached ?? await _contactCache.GetAsync()).Contacts);
        if (cached is not null && !_contactCache.IsFresh)
        {
            BackgroundRefresh = RefreshInBackgroundAsync();
        }
    });

    /// <summary>Gets the background refresh started by the last load, if any; awaited by tests.</summary>
    internal Task? BackgroundRefresh { get; private set; }

    private async Task RefreshInBackgroundAsync()
    {
        try
        {
            var refresh = await _contactCache.RefreshAsync();
            if (refresh.Changed)
            {
                _dispatcher.Post(() => ShowContacts(refresh.Snapshot.Contacts));
            }
        }
        catch (Exception ex)
        {
            // The cached contacts stay visible; the next load tries again.
            Logger.LogWarning(ex, "Refreshing the start page contacts failed");
        }
    }

    private void ShowContacts(IReadOnlyList<SocialContact> stored)
    {
        _stored = stored;
        var settings = _widgets.Current;
        var now = _time.GetUtcNow();
        var callLogAvailable = _features.IsEnabled(FeatureNames.CallLog) && _features.IsEnabled(FeatureNames.Diary);
        var candidates = new List<ContactAvatarViewModel>();
        foreach (var contact in Select(stored, settings.SelectedContactIds))
        {
            var id = contact.Id;
            var actions = new List<(string, string, Func<Task>)>
            {
                (AppResources.MenuActionCall, Icons.Call, () => CallContactAsync(id))
            };
            if (callLogAvailable)
            {
                actions.Add((AppResources.MenuActionRecentCalls, Icons.History, () => _navigation.GoToAsync(DiaryFilters.CreateLocation(DiaryFilter.Calls))));
            }

            var lastCall = ContactPresentation.GetLastCallText(contact.LastCalledAtUtc, now, _time.LocalTimeZone);
            candidates.Add(new ContactAvatarViewModel(contact, lastCall, () => CallContactAsync(id), actions, _menus));
        }

        if (CreatePhoneTile() is { } phoneTile)
        {
            candidates.Add(phoneTile);
        }

        Layout = settings.ContactsLayout;
        Show(DashboardCollectionReconciler.KeepUnchanged(Contacts, candidates, (shown, fresh) => shown.ShowsSameAs(fresh)));
        IsAvailable = Contacts.Count > 0;
    }

    private void Show(IReadOnlyList<ContactAvatarViewModel> contacts)
    {
        DashboardCollectionReconciler.Reconcile(Contacts, contacts);
        FillGridRows();
    }

    private void FillGridRows()
    {
        var columns = GridColumnCount;
        var phoneTile = Contacts.FirstOrDefault(c => c.IsPhoneTile);
        var desired = DashboardTileRowLayout.Arrange(Contacts.Where(c => !c.IsPhoneTile).ToList(), phoneTile, columns)
            .Select(row => Rows.FirstOrDefault(r => r.Holds(row.Tiles, columns, row.FirstColumn)) ?? new ContactWidgetRow(row.Tiles, columns, row.FirstColumn))
            .ToList();
        DashboardCollectionReconciler.Reconcile(Rows, desired);
    }

    private ContactAvatarViewModel? CreatePhoneTile() =>
        _widgets.Current.ShowPhoneTile && _policy.AreExternalAppsAllowed
            ? ContactAvatarViewModel.CreatePhoneTile(AppResources.DashboardPhoneTileLabel, OpenDialerAsync, _menus)
            : null;

    private Task OpenDialerAsync() => RunSafeAsync(async () =>
    {
        if (!await _dialer.OpenDialerAsync())
        {
            ErrorMessage = AppResources.DashboardPhoneUnavailable;
        }
    });

    private void OnPolicyChanged(object? sender, EventArgs e) => _dispatcher.Post(() =>
    {
        if (_isLoaded)
        {
            ShowContacts(_stored);
        }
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
