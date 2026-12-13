using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Apps;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Gamification;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Theming;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Guards the start page against rebuilding its tiles on every appearance (issue #54): a reload with unchanged data keeps
/// every bound collection, tile and row instance, and real changes still show at once.
/// </summary>
public sealed class DashboardReloadStabilityTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 17, 0, 0, TimeSpan.Zero);

    private readonly ManualTimeProvider _time = new(Now);
    private readonly WidgetActionMenuViewModel _menus = new();
    private readonly FakePhoneCallLauncher _phone = new();
    private readonly FakeNavigation _navigation = new();
    private readonly FakeFeatureFlagService _features = new();
    private readonly FakeSettingsService _settings = new();

    // Reconciler

    [Fact]
    public void Reconcile_WithTheSameItems_ChangesNothing()
    {
        var (a, b, c) = (new Item("a"), new Item("b"), new Item("c"));
        var target = new ObservableCollection<Item>([a, b, c]);
        var events = Record(target);

        Assert.False(DashboardCollectionReconciler.Reconcile(target, [a, b, c]));
        Assert.Empty(events);
    }

    [Fact]
    public void Reconcile_InsertsRemovesMovesAndReplacesOnlyWhatChanged()
    {
        var (a, b, c, d) = (new Item("a"), new Item("b"), new Item("c"), new Item("d"));
        var target = new ObservableCollection<Item>([a, b, c]);
        var events = Record(target);

        Assert.True(DashboardCollectionReconciler.Reconcile(target, [d, a, b, c]));
        Assert.Equal([NotifyCollectionChangedAction.Add], events);

        events.Clear();
        DashboardCollectionReconciler.Reconcile(target, [d, a, c]);
        Assert.Equal([d, a, c], target);
        Assert.DoesNotContain(NotifyCollectionChangedAction.Reset, events);
        Assert.Single(events);

        events.Clear();
        DashboardCollectionReconciler.Reconcile(target, [c, d, a]);
        Assert.Equal([c, d, a], target);
        Assert.All(events, e => Assert.Equal(NotifyCollectionChangedAction.Move, e));

        events.Clear();
        var e2 = new Item("e");
        DashboardCollectionReconciler.Reconcile(target, [c, e2, a]);
        Assert.Equal([c, e2, a], target);
        Assert.Equal([NotifyCollectionChangedAction.Replace], events);

        events.Clear();
        DashboardCollectionReconciler.Reconcile(target, []);
        Assert.Empty(target);
        Assert.All(events, e => Assert.Equal(NotifyCollectionChangedAction.Remove, e));
    }

    [Fact]
    public void KeepUnchanged_SwapsMatchingCandidatesForTheShownInstances()
    {
        var shown = new[] { new Item("a"), new Item("b") };
        var fresh = new[] { new Item("b"), new Item("x"), new Item("a") };

        var result = DashboardCollectionReconciler.KeepUnchanged(shown, fresh, (s, f) => s.Name == f.Name);

        Assert.Same(shown[1], result[0]);
        Assert.Same(fresh[1], result[1]);
        Assert.Same(shown[0], result[2]);
    }

    // Contacts

    [Fact]
    public async Task Contacts_ReloadedWithUnchangedData_KeepEveryTileAndRow()
    {
        var section = CreateContacts([Contact("A"), Contact("B"), Contact("C"), Contact("D"), Contact("E")]);
        await section.LoadCommand.ExecuteAsync(null);
        var contacts = section.Contacts.ToList();
        var rows = section.Rows.ToList();
        var contactEvents = Record(section.Contacts);
        var rowEvents = Record(section.Rows);

        await section.LoadCommand.ExecuteAsync(null);
        await section.LoadCommand.ExecuteAsync(null);

        Assert.Empty(contactEvents);
        Assert.Empty(rowEvents);
        Assert.Equal(contacts, section.Contacts);
        Assert.Equal(rows, section.Rows);
        Assert.True(section.IsAvailable);
    }

    [Fact]
    public async Task Contacts_ARenamedContact_ReplacesOnlyItsRow()
    {
        var people = new List<SocialContact> { Contact("A"), Contact("B"), Contact("C"), Contact("D"), Contact("E") };
        var section = CreateContacts(people);
        await section.LoadCommand.ExecuteAsync(null);
        var firstRow = section.Rows[0];
        var secondRow = section.Rows[1];
        var untouched = section.Contacts[1];

        people[4].DisplayName = "Eva";
        await section.LoadCommand.ExecuteAsync(null);

        Assert.Same(firstRow, section.Rows[0]);
        Assert.NotSame(secondRow, section.Rows[1]);
        Assert.Equal("Eva", section.Rows[1].Contacts[0].Name);
        Assert.Same(untouched, section.Contacts[1]);
    }

    [Fact]
    public async Task Contacts_AddedRemovedAndReorderedContacts_ShowAtOnce()
    {
        var people = new List<SocialContact> { Contact("A"), Contact("B") };
        var section = CreateContacts(people);
        await section.LoadCommand.ExecuteAsync(null);

        people.Add(Contact("C"));
        await section.LoadCommand.ExecuteAsync(null);
        Assert.Equal(["A", "B", "C"], Names(section));

        people[2].Importance = ContactImportance.Heart;
        await section.LoadCommand.ExecuteAsync(null);
        Assert.Equal(["C", "A", "B"], Names(section));

        people.RemoveAt(0);
        await section.LoadCommand.ExecuteAsync(null);
        Assert.Equal(["C", "B"], Names(section));
        Assert.Equal(["C", "B"], section.Contacts.Select(c => c.Name));
    }

    [Fact]
    public async Task Contacts_ANewCall_UpdatesTheLastCallText()
    {
        var people = new List<SocialContact> { Contact("A") };
        var section = CreateContacts(people);
        await section.LoadCommand.ExecuteAsync(null);
        var before = section.Contacts[0];
        Assert.False(before.HasLastCall);

        people[0].LastCalledAtUtc = Now.UtcDateTime.AddMinutes(-5);
        await section.LoadCommand.ExecuteAsync(null);

        Assert.NotSame(before, section.Contacts[0]);
        Assert.True(section.Rows[0].Contacts[0].HasLastCall);
    }

    [Fact]
    public async Task Contacts_TheCallLogSwitchedOff_ReplacesTheTilesWithTheShorterMenu()
    {
        var section = CreateContacts([Contact("A")]);
        await section.LoadCommand.ExecuteAsync(null);
        Assert.Equal(2, section.Contacts[0].MenuActions.Count);

        _features.Disabled.Add(FeatureNames.CallLog);
        await section.LoadCommand.ExecuteAsync(null);

        Assert.Single(section.Contacts[0].MenuActions);
    }

    [Fact]
    public async Task Contacts_ATextSizeChange_RearrangesTheRowsAndTheNextReloadKeepsThem()
    {
        var section = CreateContacts([Contact("A"), Contact("B"), Contact("C"), Contact("D")]);
        await section.LoadCommand.ExecuteAsync(null);
        section.Activate();
        var tiles = section.Contacts.ToList();

        _settings.Save(new AppSettings { TextScale = TextScale.ExtraLarge });
        Assert.Equal(2, section.Rows.Count);
        Assert.All(section.Rows, r => Assert.Equal(2, r.Columns));
        Assert.Equal(tiles, section.Contacts);

        var rows = section.Rows.ToList();
        var rowEvents = Record(section.Rows);
        await section.LoadCommand.ExecuteAsync(null);
        Assert.Empty(rowEvents);
        Assert.Equal(rows, section.Rows);
        section.Deactivate();
    }

    [Fact]
    public async Task Contacts_FeatureSwitchedOff_EmptiesTheSection()
    {
        var section = CreateContacts([Contact("A")]);
        await section.LoadCommand.ExecuteAsync(null);

        _features.Disabled.Add(FeatureNames.Contacts);
        await section.LoadCommand.ExecuteAsync(null);

        Assert.Empty(section.Contacts);
        Assert.Empty(section.Rows);
        Assert.False(section.IsAvailable);
    }

    // Places

    [Fact]
    public async Task Places_ReloadedWithUnchangedData_KeepEveryTileAndRow()
    {
        var section = CreatePlaces([Place("Daheim", PlaceIcon.Home), Place("Apotheke", PlaceIcon.Pharmacy), Place("Schule", PlaceIcon.School)]);
        await section.LoadCommand.ExecuteAsync(null);
        var places = section.Places.ToList();
        var rows = section.Rows.ToList();
        var placeEvents = Record(section.Places);
        var rowEvents = Record(section.Rows);

        await section.LoadCommand.ExecuteAsync(null);

        Assert.Empty(placeEvents);
        Assert.Empty(rowEvents);
        Assert.Equal(places, section.Places);
        Assert.Equal(rows, section.Rows);
    }

    [Fact]
    public async Task Places_ARenamedOrMovedPlace_ReplacesOnlyItsTile()
    {
        var all = new List<Place> { Place("Daheim", PlaceIcon.Home), Place("Apotheke", PlaceIcon.Pharmacy), Place("Schule", PlaceIcon.School) };
        var section = CreatePlaces(all);
        await section.LoadCommand.ExecuteAsync(null);
        var home = section.Places[0];
        var firstRow = section.Rows[0];
        var secondRow = section.Rows[1];

        all[2].Name = "Volksschule";
        await section.LoadCommand.ExecuteAsync(null);
        Assert.Equal("Volksschule", section.Rows[1].Places[0].Name);
        Assert.NotSame(secondRow, section.Rows[1]);
        Assert.Same(firstRow, section.Rows[0]);

        all[0].Latitude = 47.1;
        await section.LoadCommand.ExecuteAsync(null);
        Assert.NotSame(home, section.Places[0]);
    }

    // Apps

    [Fact]
    public async Task Apps_ReloadedWithUnchangedData_KeepEveryTileAndRow()
    {
        var (section, _) = CreateApps("com.whatsapp", "com.camera");
        await section.LoadCommand.ExecuteAsync(null);
        var apps = section.Apps.ToList();
        var rows = section.Rows.ToList();
        var drawer = section.DrawerRows.ToList();
        var events = new[] { Record(section.Apps), Record(section.Rows), Record(section.DrawerRows) };

        await section.LoadCommand.ExecuteAsync(null);

        Assert.All(events, Assert.Empty);
        Assert.Equal(apps, section.Apps);
        Assert.Equal(rows, section.Rows);
        Assert.Equal(drawer, section.DrawerRows);
    }

    [Fact]
    public async Task Apps_AChosenAppAddedOrUninstalled_ShowsAtOnce()
    {
        var (section, quickLaunch) = CreateApps("com.whatsapp");
        await section.LoadCommand.ExecuteAsync(null);
        var whatsApp = section.Apps[0];

        quickLaunch.Save(["com.whatsapp", "com.camera"]);
        await section.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["WhatsApp", "Kamera"], section.Rows.SelectMany(r => r.Apps).Select(a => a.Name));
        Assert.Same(whatsApp, section.Apps[0]);

        quickLaunch.Save(["com.camera"]);
        await section.LoadCommand.ExecuteAsync(null);
        Assert.Equal(["Kamera"], section.DrawerRows.SelectMany(r => r.Apps).Select(a => a.Name));
    }

    [Fact]
    public async Task Apps_ATextSizeChange_RearrangesTheRows()
    {
        var (section, _) = CreateApps("com.whatsapp", "com.camera", "com.radio");
        await section.LoadCommand.ExecuteAsync(null);
        section.Activate();
        Assert.Single(section.Rows);

        _settings.Save(new AppSettings { TextScale = TextScale.ExtraLarge });

        Assert.Equal(2, section.Rows.Count);
        Assert.All(section.Rows, r => Assert.Equal(2, r.Columns));
        section.Deactivate();
    }

    // Lists

    [Fact]
    public void ListWidget_ShowsTheSameOnlyWithTheSameTitleCountsAndPreview()
    {
        var list = new List { Id = Guid.NewGuid(), Title = "Einkauf", Type = ListType.Shopping };
        ListDetails Details(params string[] open) => new(list, open.Select((t, i) => new ListItem { Id = Guid.NewGuid(), ListId = list.Id, Text = t, SortOrder = i }).ToList());

        var shown = new DashboardListWidgetViewModel(Details("Milch", "Brot"), _ => Task.CompletedTask, _ => Task.CompletedTask, new WidgetActionMenuViewModel());

        Assert.True(shown.ShowsSameAs(new DashboardListWidgetViewModel(Details("Milch", "Brot"), _ => Task.CompletedTask, _ => Task.CompletedTask, new WidgetActionMenuViewModel())));
        Assert.False(shown.ShowsSameAs(new DashboardListWidgetViewModel(Details("Milch", "Butter"), _ => Task.CompletedTask, _ => Task.CompletedTask, new WidgetActionMenuViewModel())));
        Assert.False(shown.ShowsSameAs(new DashboardListWidgetViewModel(Details("Milch", "Brot", "Eier"), _ => Task.CompletedTask, _ => Task.CompletedTask, new WidgetActionMenuViewModel())));
    }

    // Hints

    [Fact]
    public async Task HeadsUp_ANewHint_KeepsTheHintsAlreadyShown()
    {
        var cards = new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), _time, NullLogger<CardService>.Instance);
        var stack = new HeadsUpStackViewModel(cards, _phone, _navigation, new InlineUiDispatcher(), _time, _menus, NullLogger<HeadsUpStackViewModel>.Instance);
        await PublishAsync(cards, "Eins");
        await stack.LoadCommand.ExecuteAsync(null);
        var first = Assert.Single(stack.Notices);

        _time.Advance(TimeSpan.FromMinutes(1));
        await PublishAsync(cards, "Zwei");
        var events = Record(stack.Notices);
        await stack.LoadCommand.ExecuteAsync(null);

        Assert.Equal(2, stack.Notices.Count);
        Assert.Same(first, stack.Notices[1]);
        Assert.Equal([NotifyCollectionChangedAction.Add], events);
    }

    // Elephant

    [Fact]
    public void TamagotchiStatus_ReadAgainWithTheSameContent_IsEquivalent()
    {
        static TamagotchiStatus Status(double amount) => new(
            TamagotchiMood.Happy,
            0.5,
            new TamagotchiActivity(1, 2, 3, 4),
            [new TamagotchiCategoryStatus(TamagotchiCategory.Calls, true, amount, 2)],
            TimeSpan.FromHours(48));

        Assert.True(TamagotchiStatus.AreEquivalent(Status(1), Status(1)));
        Assert.False(TamagotchiStatus.AreEquivalent(Status(1), Status(2)));
        Assert.False(TamagotchiStatus.AreEquivalent(null, Status(1)));
        Assert.True(TamagotchiStatus.AreEquivalent(null, null));
    }

    // Tile sizes

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void TileSize_WithoutARealWidth_IsNotApplied(double width)
    {
        var tracker = new ColumnTileSizeTracker();

        Assert.False(tracker.TryUpdate(width, out _));
        Assert.Null(tracker.Applied);
    }

    [Fact]
    public void TileSize_IsOnlyAppliedWhenItChanges()
    {
        var tracker = new ColumnTileSizeTracker();

        Assert.True(tracker.TryUpdate(70, out var size));
        Assert.Equal(ContactTileMetrics.ForColumnWidth(70), size);
        Assert.False(tracker.TryUpdate(70, out _));
        Assert.True(tracker.TryUpdate(60, out _));
        Assert.False(tracker.TryUpdate(0, out _));
        Assert.Equal(ContactTileMetrics.ForColumnWidth(60), tracker.Applied);
    }

    [Fact]
    public void TileSize_StartingWithTheSizeOfASiblingTile_SkipsTheFirstSameWidth()
    {
        var tracker = new ColumnTileSizeTracker(ContactTileMetrics.ForColumnWidth(80));

        Assert.False(tracker.TryUpdate(80, out _));
        Assert.True(tracker.TryUpdate(50, out _));
    }

    [Fact]
    public void Tiles_ApplyTheirSizeOnlyThroughTheTracker()
    {
        foreach (var file in new[] { "ContactWidgetTile.xaml.cs", "AppWidgetTile.xaml.cs" })
        {
            var code = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind/Controls/" + file));
            Assert.Contains("new ColumnTileSizeTracker(s_lastSize)", code, StringComparison.Ordinal);
            Assert.Contains("_size.TryUpdate(Width, out var size)", code, StringComparison.Ordinal);
        }
    }

    private static List<NotifyCollectionChangedAction> Record<T>(ObservableCollection<T> collection)
    {
        var events = new List<NotifyCollectionChangedAction>();
        collection.CollectionChanged += (_, e) => events.Add(e.Action);
        return events;
    }

    private static List<string> Names(DashboardContactsViewModel section) =>
        section.Rows.SelectMany(r => r.Contacts).Select(c => c.Name).ToList();

    private static Task PublishAsync(CardService cards, string title) =>
        cards.PublishAsync(new ProactiveCard { CardType = ProactiveCardType.General, Title = title, ShortText = title });

    private DashboardContactsViewModel CreateContacts(IReadOnlyList<SocialContact> contacts)
    {
        var service = new DashboardViewModelTests.StubContactService(contacts, "1");
        return new(service, new PassThroughContactCache(service), _features, _phone, _navigation, _menus, new FakeDashboardWidgetSettingsService(), _time, _settings, new InlineUiDispatcher(), NullLogger<DashboardContactsViewModel>.Instance);
    }

    private DashboardPlacesViewModel CreatePlaces(IReadOnlyList<Place> places) =>
        new(new DashboardViewModelTests.StubPlaceService(places), _features, new DashboardViewModelTests.StubMapLauncher(), _menus, new FakeDashboardWidgetSettingsService(), new FakeSettingsService(), new InlineUiDispatcher(), NullLogger<DashboardPlacesViewModel>.Instance);

    private (DashboardAppsViewModel Section, FakeQuickLaunchAppSettingsService QuickLaunch) CreateApps(params string[] chosen)
    {
        var quickLaunch = new FakeQuickLaunchAppSettingsService();
        quickLaunch.Save(chosen);
        var kiosk = new FakeKioskService();
        var catalog = new FakeInstalledAppCatalog(
            new InstalledAppInfo("com.whatsapp", "WhatsApp", "/cache/app-icons/com.whatsapp.png"),
            new InstalledAppInfo("com.camera", "Kamera"),
            new InstalledAppInfo("com.radio", "Radio"));
        var section = new DashboardAppsViewModel(
            quickLaunch, _settings, catalog, new FakeExternalAppLauncher(), new FakeAppUsageHistoryService(), kiosk, new FakeExternalAppPolicy(kiosk), _navigation, new FakeAdminSession(), new InlineUiDispatcher(), NullLogger<DashboardAppsViewModel>.Instance);
        return (section, quickLaunch);
    }

    private static SocialContact Contact(string name) =>
        new() { Id = Guid.NewGuid(), DisplayName = name, IsActive = true };

    private static Place Place(string name, PlaceIcon icon) =>
        new() { Id = Guid.NewGuid(), Name = name, Icon = icon, Latitude = 48.2, Longitude = 16.4 };

    private sealed class Item(string name)
    {
        public string Name { get; } = name;
    }
}
