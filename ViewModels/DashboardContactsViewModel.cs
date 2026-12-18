using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Diary;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Phone;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Theming;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The contact widgets on the start page (issue #29): photo or initials, name and the last call, as a list or as a
/// grid of round avatars, two per row or one per row for large text. Only the favorites are shown (issue #119); without any the section stays hidden.
/// If the admin switched it on (issue #98), a phone tile closes the section; it opens the own phone page (issue #97), in the kiosk mode too.
/// </summary>
public sealed partial class DashboardContactsViewModel : DashboardWidgetSectionViewModel
{
    /// <summary>Columns of the grid layout for the default text size.</summary>
    public const int DefaultContactGridColumns = 4;

    private readonly IContactService _contacts;
    private readonly IContactCacheService _contactCache;
    private readonly IContactFavoritesService _favorites;
    private readonly IFeatureFlagService _features;
    private readonly IPhoneCallLauncher _phone;
    private readonly IInCallNavigator _inCallNavigator;
    private readonly INavigationService _navigation;
    private readonly WidgetActionMenuViewModel _menus;
    private readonly IDashboardWidgetSettingsService _widgets;
    private readonly TimeProvider _time;
    private readonly IUiDispatcher _dispatcher;
    private readonly IHomeWidgetLayoutRepository? _widgetLayout;
    private IReadOnlyList<Guid>? _manualOrder;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardContactsViewModel"/> class.
    /// </summary>
    public DashboardContactsViewModel(
        IContactService contacts,
        IContactCacheService contactCache,
        IContactFavoritesService favorites,
        IFeatureFlagService features,
        IPhoneCallLauncher phone,
        INavigationService navigation,
        WidgetActionMenuViewModel menus,
        IDashboardWidgetSettingsService widgets,
        TimeProvider time,
        ISettingsService settings,
        IUiDispatcher dispatcher,
        ILogger<DashboardContactsViewModel> logger,
        IInCallNavigator? inCallNavigator = null,
        IHomeWidgetLayoutRepository? widgetLayout = null)
        : base(logger, settings, dispatcher, ResponsiveGridColumns.Contacts)
    {
        _contacts = contacts;
        _contactCache = contactCache;
        _favorites = favorites;
        _features = features;
        _inCallNavigator = inCallNavigator ?? new UnsupportedInCallNavigator();
        _phone = phone;
        _navigation = navigation;
        _menus = menus;
        _widgets = widgets;
        _time = time;
        _dispatcher = dispatcher;
        _widgetLayout = widgetLayout;
    }

    /// <summary>Gets the contacts shown.</summary>
    public ObservableCollection<ContactAvatarViewModel> Contacts { get; } = new();

    /// <summary>Gets the <see cref="Contacts"/> in rows of two, or of one for large text, for the grid layout.</summary>
    public ObservableCollection<ContactWidgetRow> Rows { get; } = new();

    /// <summary>Contacts for the start page: only the active favorites (issue #119), in the order of <see cref="StartPageContacts"/>.</summary>
    public static IEnumerable<SocialContact> Select(IEnumerable<SocialContact> contacts, IReadOnlySet<Guid> favoriteIds) =>
        StartPageContacts.SelectFavorites(contacts, favoriteIds);

    /// <summary>Gets the columns of the grid layout for the current text size.</summary>
    public int ContactGridColumns => GridColumnCount;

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
            Show([]);
            IsAvailable = false;
            return;
        }

        await _favorites.EnsureMigratedAsync();
        await LoadManualOrderAsync();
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

    private async Task LoadManualOrderAsync()
    {
        if (_widgetLayout is null)
        {
            _manualOrder = null;
            return;
        }

        try
        {
            var instance = await _widgetLayout.GetFirstByTypeAsync(HomeWidgetTypes.ContactsFavorites);
            if (instance is null)
            {
                _manualOrder = null;
                return;
            }

            var config = HomeWidgetConfigSerializer.Deserialize<FavoritesWidgetConfig>(instance.ConfigJson);
            _manualOrder = config.ManualOrder && config.OrderedContactIds.Count > 0
                ? config.OrderedContactIds
                : null;
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Could not read manual contact order from favorites widget config");
            _manualOrder = null;
        }
    }

    private void ShowContacts(IReadOnlyList<SocialContact> stored)
    {
        var settings = _widgets.Current;
        var now = _time.GetUtcNow();
        var callLogAvailable = _features.IsEnabled(FeatureNames.CallLog) && _features.IsEnabled(FeatureNames.Diary);
        var candidates = new List<ContactAvatarViewModel>();
        foreach (var contact in StartPageContacts.SelectFavorites(stored, _favorites.FavoriteIds, _manualOrder))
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
        _widgets.Current.ShowPhoneTile
            ? ContactAvatarViewModel.CreatePhoneTile(AppResources.DashboardPhoneTileLabel, OpenPhoneAsync, _menus)
            : null;

    private Task OpenPhoneAsync() => RunSafeAsync(() => _inCallNavigator.TryOpenRunningCall()
        ? Task.CompletedTask
        : _navigation.GoToAsync(Routes.PhoneTab));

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
