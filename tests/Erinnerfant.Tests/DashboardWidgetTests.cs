using System.Xml.Linq;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Lists;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// The configurable widget sections of the start page: contacts and places as a list or a grid with a chosen
/// selection (issue #29), the open lists with a compact preview and the check-off overlay (issue #11), and their
/// settings page in the fixed "Sehr klein" size (issue #23).
/// </summary>
public sealed class DashboardWidgetTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 17, 4, 30, TimeSpan.Zero);
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private readonly ManualTimeProvider _time = new(Now);
    private readonly WidgetActionMenuViewModel _menus = new();
    private readonly FakePhoneCallLauncher _phone = new();
    private readonly FakeNavigation _navigation = new();
    private readonly FakeFeatureFlagService _features = new();
    private readonly TestDatabase _db = new();
    private readonly FeatureFlagService _realFeatures;
    private readonly ListService _listService;

    public DashboardWidgetTests()
    {
        _realFeatures = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
        _listService = new ListService(_db.Lists, _db.Database, _db.People, _realFeatures, _time, NullLogger<ListService>.Instance);
    }

    public Task InitializeAsync() => _realFeatures.InitializeAsync();

    public async Task DisposeAsync()
    {
        _realFeatures.Dispose();
        await _db.DisposeAsync();
    }

    // Settings storage

    [Fact]
    public void Storage_WithoutStoredValues_UsesTheGridAndTheAutomaticChoice()
    {
        var settings = DashboardWidgetSettingsStorage.FromStoredValues(_ => null, NullLogger.Instance);

        Assert.Equal(DashboardWidgetLayout.Grid, settings.ContactsLayout);
        Assert.Equal(DashboardWidgetLayout.Grid, settings.PlacesLayout);
        Assert.Equal(DashboardWidgetLayout.Grid, settings.ListsLayout);
        Assert.Empty(settings.SelectedContactIds);
        Assert.Empty(settings.SelectedPlaceIds);
    }

    [Fact]
    public void Storage_RoundTripsTheChosenIds()
    {
        var contact = Guid.NewGuid();
        var place = Guid.NewGuid();
        var original = new DashboardWidgetSettings
        {
            SelectedContactIds = new HashSet<Guid> { contact },
            SelectedPlaceIds = new HashSet<Guid> { place }
        };

        var stored = DashboardWidgetSettingsStorage.ToStoredValues(original);
        var read = DashboardWidgetSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance);

        Assert.Equal([contact], read.SelectedContactIds);
        Assert.Equal([place], read.SelectedPlaceIds);
        Assert.DoesNotContain(stored.Keys, key => key.Contains("Layout", StringComparison.Ordinal));
    }

    [Fact]
    public void Storage_IgnoresInvalidIdsAndTheLayoutsOfEarlierVersions()
    {
        var valid = Guid.NewGuid();
        var stored = new Dictionary<string, string>
        {
            ["dashboard.contactsLayout"] = "List",
            ["dashboard.placesLayout"] = "List",
            ["dashboard.listsLayout"] = "List",
            [DashboardWidgetSettingsStorage.ContactIdsKey] = $"kaputt,{valid}"
        };

        var read = DashboardWidgetSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance);

        Assert.Equal(DashboardWidgetLayout.Grid, read.ContactsLayout);
        Assert.Equal(DashboardWidgetLayout.Grid, read.PlacesLayout);
        Assert.Equal(DashboardWidgetLayout.Grid, read.ListsLayout);
        Assert.Equal([valid], read.SelectedContactIds);
    }

    // Contacts

    [Fact]
    public void ContactSelection_WithoutFavorites_ShowsNobody()
    {
        // Issue #119: the start page shows only favorites; there is no automatic fallback any more.
        var contacts = Enumerable.Range(1, 8).Select(i => Contact($"K{i}")).Append(Contact("Herz", ContactImportance.Heart)).ToList();

        Assert.Empty(DashboardContactsViewModel.Select(contacts, new HashSet<Guid>()));
    }

    [Fact]
    public void ContactSelection_ShowsOnlyTheChosenActiveContacts()
    {
        var anna = Contact("Anna");
        var ben = Contact("Ben", ContactImportance.Heart);
        var old = Contact("Old", isActive: false);
        var carl = Contact("Carl");

        var shown = DashboardContactsViewModel.Select([anna, ben, old, carl], new HashSet<Guid> { anna.Id, ben.Id, old.Id });

        Assert.Equal(["Ben", "Anna"], shown.Select(c => c.DisplayName));
    }

    [Theory]
    [InlineData(0, "Heute telefoniert")]
    [InlineData(1, "Gestern telefoniert")]
    [InlineData(3, "Vor 3 Tagen telefoniert")]
    [InlineData(45, "Vor über einem Monat telefoniert")]
    public void LastCall_IsDescribedInCalendarDays(int daysAgo, string expected)
    {
        var text = ContactPresentation.GetLastCallText(Now.UtcDateTime.AddDays(-daysAgo), Now, TimeZoneInfo.Utc);

        Assert.Equal(expected, text);
    }

    [Fact]
    public void LastCall_IsEmptyForNeverCalledContacts()
    {
        Assert.Equal(string.Empty, ContactPresentation.GetLastCallText(null, Now, TimeZoneInfo.Utc));
    }

    [Fact]
    public async Task Contacts_FollowTheChosenLayoutAndSelectionAndShowTheLastCall()
    {
        var anna = Contact("Anna", lastCalled: Now.UtcDateTime.AddDays(-1));
        var ben = Contact("Ben");
        var carl = Contact("Carl");
        var widgets = new FakeDashboardWidgetSettingsService(new DashboardWidgetSettings
        {
            ContactsLayout = DashboardWidgetLayout.List,
            SelectedContactIds = new HashSet<Guid> { anna.Id, carl.Id }
        });
        var section = CreateContacts([anna, ben, carl], widgets);

        await section.LoadCommand.ExecuteAsync(null);

        Assert.True(section.IsList);
        Assert.False(section.IsGrid);
        Assert.Equal(["Anna", "Carl"], section.Contacts.Select(c => c.Name));
        Assert.True(section.Contacts[0].HasLastCall);
        Assert.False(section.Contacts[1].HasLastCall);
        Assert.Contains(section.Contacts[0].LastCallText, section.Contacts[0].AccessibleName, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Contacts_InTheGrid_AreArrangedInRowsOfTheNormalColumnCount()
    {
        var section = CreateContacts(
            [Contact("A"), Contact("B"), Contact("C"), Contact("D"), Contact("E")],
            new FakeDashboardWidgetSettingsService());

        await section.LoadCommand.ExecuteAsync(null);

        Assert.True(section.IsGrid);
        Assert.Equal(4, section.ContactGridColumns);
        Assert.Equal(2, section.Rows.Count);
        Assert.Equal(["A", "B", "C", "D"], section.Rows[0].Contacts.Select(c => c.Name));
        Assert.Equal(["E"], section.Rows[1].Contacts.Select(c => c.Name));
        Assert.All(section.Rows, row => Assert.Equal(4, row.Columns));
    }

    [Fact]
    public async Task Contacts_InTheGrid_KeepTheColumnCountInAShortLastRow()
    {
        var section = CreateContacts(
            [Contact("A"), Contact("B"), Contact("C"), Contact("D"), Contact("E"), Contact("F")],
            new FakeDashboardWidgetSettingsService());

        await section.LoadCommand.ExecuteAsync(null);

        var last = section.Rows[^1];
        Assert.Equal(["E", "F"], last.Contacts.Select(c => c.Name));
        Assert.Equal(section.Rows[0].Columns, last.Columns);
    }

    // Places

    [Fact]
    public void PlaceSelection_WithoutChoice_FallsBackToTheAutomaticChoice()
    {
        var places = new[] { Place("Apotheke", PlaceIcon.Pharmacy, 5), Place("Daheim", PlaceIcon.Home), Place("Auto", PlaceIcon.Car, 50) };

        Assert.Equal(["Daheim", "Apotheke"], DashboardPlacesViewModel.Select(places, new HashSet<Guid>()).Select(p => p.Name));
    }

    [Fact]
    public void PlaceSelection_ShowsOnlyTheChosenPlacesWithAPosition()
    {
        var pharmacy = Place("Apotheke", PlaceIcon.Pharmacy);
        var school = Place("Schule", PlaceIcon.School);
        var unknown = Place("Irgendwo", PlaceIcon.None, withPosition: false);
        var car = Place("Auto", PlaceIcon.Car);

        var shown = DashboardPlacesViewModel.Select([pharmacy, school, unknown, car], new HashSet<Guid> { school.Id, unknown.Id, car.Id });

        Assert.Equal(["Schule"], shown.Select(p => p.Name));
    }

    [Fact]
    public async Task Places_FollowTheChosenLayout()
    {
        var places = new[] { Place("Daheim", PlaceIcon.Home), Place("Apotheke", PlaceIcon.Pharmacy), Place("Schule", PlaceIcon.School) };
        var widgets = new FakeDashboardWidgetSettingsService(new DashboardWidgetSettings { PlacesLayout = DashboardWidgetLayout.List });
        var section = new DashboardPlacesViewModel(new DashboardViewModelTests.StubPlaceService(places), _features, new DashboardViewModelTests.StubMapLauncher(), _menus, widgets, new FakeSettingsService(), new InlineUiDispatcher(), NullLogger<DashboardPlacesViewModel>.Instance);

        await section.LoadCommand.ExecuteAsync(null);
        Assert.True(section.IsList);
        Assert.Equal(3, section.Places.Count);

        widgets.Save(widgets.Current with { PlacesLayout = DashboardWidgetLayout.Grid });
        await section.LoadCommand.ExecuteAsync(null);
        Assert.True(section.IsGrid);
        Assert.Equal(2, section.Rows.Count);
    }

    // Open lists

    [Fact]
    public void OpenList_CountsListsWithoutEntriesOrWithUncheckedOnes()
    {
        var list = new List { Id = Guid.NewGuid(), Title = "Einkauf", Type = ListType.Shopping };

        Assert.True(DashboardListsViewModel.IsOpen(new ListSummary(list, ListItemCounts.Empty)));
        Assert.True(DashboardListsViewModel.IsOpen(new ListSummary(list, new ListItemCounts(3, 2))));
        Assert.False(DashboardListsViewModel.IsOpen(new ListSummary(list, new ListItemCounts(3, 3))));
    }

    [Fact]
    public void ListWidget_PreviewsThreeOpenEntriesWithEllipsisAndTheRemainingCount()
    {
        var details = Details("Urlaub", ListType.Packing, Enumerable.Range(1, 20).Select(i => ($"Teil {i}", i == 1)).ToArray());

        var widget = new DashboardListWidgetViewModel(details, _ => Task.CompletedTask, _ => Task.CompletedTask, new WidgetActionMenuViewModel());

        Assert.Equal(["Teil 2", "Teil 3", "Teil 4…"], widget.PreviewItems);
        Assert.Equal("+ 16 weitere offen", widget.RemainingText);
        Assert.Equal("Packen · 19 offen", widget.SummaryText);
        Assert.Equal(19, widget.OpenCount);
    }

    [Fact]
    public void ListWidget_WithFewEntries_ShowsThemWithoutEllipsisOrRemainingCount()
    {
        var widget = new DashboardListWidgetViewModel(Details("Einkauf", ListType.Shopping, ("Milch", false), ("Brot", false)), _ => Task.CompletedTask, _ => Task.CompletedTask, new WidgetActionMenuViewModel());

        Assert.Equal(["Milch", "Brot"], widget.PreviewItems);
        Assert.False(widget.HasRemaining);
        Assert.Equal("2 offen", widget.OpenCountText);
    }

    [Fact]
    public void ListWidget_ShortensLongEntries()
    {
        var text = DashboardListWidgetViewModel.Shorten(new string('a', 60), moreFollow: false);

        Assert.Equal(DashboardListWidgetViewModel.MaxPreviewLength, text.Length);
        Assert.EndsWith("…", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ListWidget_WithoutEntries_SaysItIsEmpty()
    {
        var widget = new DashboardListWidgetViewModel(Details("Neu", ListType.Other), _ => Task.CompletedTask, _ => Task.CompletedTask, new WidgetActionMenuViewModel());

        Assert.False(widget.HasPreview);
        Assert.Equal("Sonstiges · Noch leer", widget.SummaryText);
    }

    [Fact]
    public async Task Lists_ShowOnlyOpenListsInTheChosenLayout()
    {
        var shopping = await _listService.CreateListAsync("Einkauf", ListType.Shopping);
        var milk = await _listService.AddItemAsync(shopping.Id, "Milch");
        await _listService.AddItemAsync(shopping.Id, "Brot");
        var done = await _listService.CreateListAsync("Erledigt", ListType.Tasks);
        var item = await _listService.AddItemAsync(done.Id, "Anrufen");
        await _listService.SetItemCheckedAsync(item.Id, true);
        var widgets = new FakeDashboardWidgetSettingsService(new DashboardWidgetSettings { ListsLayout = DashboardWidgetLayout.List });
        var section = CreateLists(widgets);

        await section.LoadCommand.ExecuteAsync(null);

        Assert.True(section.IsAvailable);
        Assert.True(section.IsList);
        Assert.False(section.HasNoOpenLists);
        var widget = Assert.Single(section.Lists);
        Assert.Equal("Einkauf", widget.Title);
        Assert.Equal("Einkauf · 2 offen", widget.SummaryText);
        Assert.Equal(["Milch", "Brot"], widget.PreviewItems);
        Assert.NotEqual(Guid.Empty, milk.Id);
    }

    [Fact]
    public async Task Lists_WithoutOpenLists_ShowTheEmptyState()
    {
        var section = CreateLists(new FakeDashboardWidgetSettingsService());

        await section.LoadCommand.ExecuteAsync(null);

        Assert.True(section.IsAvailable);
        Assert.True(section.HasNoOpenLists);
        Assert.Empty(section.Lists);
    }

    [Fact]
    public async Task Lists_StayHiddenWhileTheFeatureIsOff()
    {
        await _listService.CreateListAsync("Einkauf", ListType.Shopping);
        _features.Disabled.Add(FeatureNames.Lists);
        var section = CreateLists(new FakeDashboardWidgetSettingsService());

        await section.LoadCommand.ExecuteAsync(null);

        Assert.False(section.IsAvailable);
        Assert.False(section.HasNoOpenLists);
        Assert.Empty(section.Lists);
    }

    [Fact]
    public async Task Lists_StayHiddenWhileTheirSectionIsSwitchedOff()
    {
        await _listService.CreateListAsync("Einkauf", ListType.Shopping);
        var widgets = new FakeDashboardWidgetSettingsService(new DashboardWidgetSettings { ShowListsSection = false });
        var section = CreateLists(widgets);

        await section.LoadCommand.ExecuteAsync(null);
        Assert.False(section.IsAvailable);
        Assert.Empty(section.Lists);

        widgets.Save(widgets.Current with { ShowListsSection = true });
        await section.LoadCommand.ExecuteAsync(null);
        Assert.True(section.IsAvailable);
        Assert.Single(section.Lists);
    }

    [Fact]
    public async Task Places_StayHiddenWhileTheirSectionIsSwitchedOff()
    {
        var places = new[] { Place("Daheim", PlaceIcon.Home) };
        var widgets = new FakeDashboardWidgetSettingsService(new DashboardWidgetSettings { ShowPlacesSection = false });
        var section = new DashboardPlacesViewModel(new DashboardViewModelTests.StubPlaceService(places), _features, new DashboardViewModelTests.StubMapLauncher(), _menus, widgets, new FakeSettingsService(), new InlineUiDispatcher(), NullLogger<DashboardPlacesViewModel>.Instance);

        await section.LoadCommand.ExecuteAsync(null);
        Assert.False(section.IsAvailable);
        Assert.Empty(section.Places);

        widgets.Save(widgets.Current with { ShowPlacesSection = true });
        await section.LoadCommand.ExecuteAsync(null);
        Assert.True(section.IsAvailable);
        Assert.Single(section.Places);
    }

    [Fact]
    public void SectionFlags_DefaultToOnAndSurviveStorage()
    {
        Assert.True(new DashboardWidgetSettings().ShowListsSection);
        Assert.True(new DashboardWidgetSettings().ShowPlacesSection);
        Assert.True(DashboardWidgetSettingsStorage.FromStoredValues(_ => null, NullLogger.Instance).ShowListsSection);

        var stored = DashboardWidgetSettingsStorage.ToStoredValues(new DashboardWidgetSettings { ShowListsSection = false, ShowPlacesSection = false });
        var read = DashboardWidgetSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance);
        Assert.False(read.ShowListsSection);
        Assert.False(read.ShowPlacesSection);

        var invalid = DashboardWidgetSettingsStorage.FromStoredValues(
            key => key == DashboardWidgetSettingsStorage.ShowPlacesSectionKey ? "vielleicht" : null,
            NullLogger.Instance);
        Assert.True(invalid.ShowPlacesSection);
    }

    [Fact]
    public async Task Overlay_ChecksOffEntriesDirectlyAndUpdatesThePreview()
    {
        var list = await _listService.CreateListAsync("Einkauf", ListType.Shopping);
        foreach (var text in new[] { "Milch", "Brot", "Eier" })
        {
            await _listService.AddItemAsync(list.Id, text);
        }

        var section = CreateLists(new FakeDashboardWidgetSettingsService());
        await section.LoadCommand.ExecuteAsync(null);
        Assert.Equal(["Milch", "Brot", "Eier"], section.Lists[0].PreviewItems);
        Assert.False(section.Lists[0].HasRemaining);

        await section.Lists[0].OpenCommand.ExecuteAsync(null);
        Assert.True(section.IsOverlayOpen);
        Assert.Equal("Einkauf", section.OverlayTitle);
        Assert.Equal(["Milch", "Brot", "Eier"], section.OverlayItems.Select(i => i.Text));

        section.OverlayItems[0].IsChecked = true;
        await WaitUntilAsync(() => section.Lists[0].OpenCount == 2);

        var stored = await _listService.GetListAsync(list.Id);
        Assert.True(stored!.Items.Single(i => i.Text == "Milch").IsChecked);
        Assert.Equal(["Brot", "Eier"], section.Lists[0].PreviewItems);
        Assert.False(section.Lists[0].HasRemaining);
        Assert.Same(section.Lists[0], section.Rows[0].Lists[0]);
    }

    [Fact]
    public async Task Overlay_ClosingAfterEverythingIsCheckedOff_RemovesTheList()
    {
        var list = await _listService.CreateListAsync("Einkauf", ListType.Shopping);
        await _listService.AddItemAsync(list.Id, "Milch");
        var section = CreateLists(new FakeDashboardWidgetSettingsService());
        await section.LoadCommand.ExecuteAsync(null);
        await section.Lists[0].OpenCommand.ExecuteAsync(null);

        section.OverlayItems[0].ToggleCommand.Execute(null);
        await WaitUntilAsync(() => section.Lists[0].OpenCount == 0);
        await section.CloseOverlayCommand.ExecuteAsync(null);

        Assert.False(section.IsOverlayOpen);
        Assert.Empty(section.OverlayItems);
        Assert.True(section.HasNoOpenLists);
    }

    [Fact]
    public async Task Overlay_OpensTheFullListOnRequest()
    {
        var list = await _listService.CreateListAsync("Einkauf", ListType.Shopping);
        var section = CreateLists(new FakeDashboardWidgetSettingsService());
        await section.LoadCommand.ExecuteAsync(null);
        await section.Lists[0].OpenCommand.ExecuteAsync(null);

        await section.OpenFullListCommand.ExecuteAsync(null);

        Assert.False(section.IsOverlayOpen);
        var (route, parameters) = Assert.Single(_navigation.Pushed);
        Assert.Equal(Routes.ListDetail, route);
        Assert.Equal(list.Id, parameters![ListNavigation.ListIdParameter]);
    }

    [Fact]
    public async Task Overlay_QuickAddPersistsTheEntryClearsTheInputAndRefreshesTheTile()
    {
        var list = await _listService.CreateListAsync("Packen", ListType.Packing);
        await _listService.AddItemAsync(list.Id, "Pass");
        await _listService.AddItemAsync(list.Id, "Ladekabel");
        var section = CreateLists(new FakeDashboardWidgetSettingsService());
        await section.LoadCommand.ExecuteAsync(null);
        await section.Lists[0].OpenCommand.ExecuteAsync(null);

        section.NewItemText = "  Sonnenbrille ";
        await section.AddItemCommand.ExecuteAsync(null);

        Assert.Equal(string.Empty, section.NewItemText);
        Assert.Equal(["Pass", "Ladekabel", "Sonnenbrille"], section.OverlayItems.Select(i => i.Text));
        Assert.Contains((await _listService.GetListAsync(list.Id))!.Items, i => i.Text == "Sonnenbrille");
        Assert.Equal(3, section.Lists[0].OpenCount);
        Assert.Equal(["Pass", "Ladekabel", "Sonnenbrille"], section.Lists[0].PreviewItems);
        Assert.False(section.Lists[0].HasRemaining);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Overlay_QuickAddIgnoresBlankInput(string text)
    {
        var list = await _listService.CreateListAsync("Einkauf", ListType.Shopping);
        await _listService.AddItemAsync(list.Id, "Milch");
        var section = CreateLists(new FakeDashboardWidgetSettingsService());
        await section.LoadCommand.ExecuteAsync(null);
        await section.Lists[0].OpenCommand.ExecuteAsync(null);

        section.NewItemText = text;
        await section.AddItemCommand.ExecuteAsync(null);

        Assert.Single(section.OverlayItems);
        Assert.Single((await _listService.GetListAsync(list.Id))!.Items);
        Assert.False(section.HasError);
    }

    [Fact]
    public async Task Overlay_KeepsCheckedEntriesVisible()
    {
        var list = await _listService.CreateListAsync("Einkauf", ListType.Shopping);
        var milk = await _listService.AddItemAsync(list.Id, "Milch");
        await _listService.AddItemAsync(list.Id, "Brot");
        await _listService.SetItemCheckedAsync(milk.Id, true);
        var section = CreateLists(new FakeDashboardWidgetSettingsService());
        await section.LoadCommand.ExecuteAsync(null);

        await section.Lists[0].OpenCommand.ExecuteAsync(null);
        section.OverlayItems[1].IsChecked = true;
        await WaitUntilAsync(() => section.Lists[0].OpenCount == 0);

        Assert.Equal(["Milch", "Brot"], section.OverlayItems.Select(i => i.Text));
        Assert.All(section.OverlayItems, i => Assert.True(i.IsChecked));
    }

    // Settings page

    [Fact]
    public async Task Settings_ChoosingContactsAndPlacesIsSaved()
    {
        var anna = Contact("Anna");
        var ben = Contact("Ben");
        var home = Place("Daheim", PlaceIcon.Home);
        var widgets = new FakeDashboardWidgetSettingsService();
        var viewModel = new DashboardWidgetSettingsViewModel(
            widgets,
            new DashboardViewModelTests.StubContactService([ben, anna, Contact("Old", isActive: false)], null),
            TestFavorites.WithoutStoredContacts(widgets),
            new DashboardViewModelTests.StubPlaceService([home, Place("Auto", PlaceIcon.Car)]),
            _features,
            new FakeAdminSession(),
            NullLogger<DashboardWidgetSettingsViewModel>.Instance);

        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.Equal(["Anna", "Ben"], viewModel.ContactPicker.AllContacts.Select(o => o.Title));
        Assert.Equal(["Daheim"], viewModel.PlaceOptions.Select(o => o.Title));
        Assert.True(viewModel.HasNoSelectedContacts);

        viewModel.ContactPicker.AllContacts[1].ToggleCommand.Execute(null);
        viewModel.PlaceOptions[0].IsSelected = true;

        Assert.Equal([ben.Id], widgets.Current.SelectedContactIds);
        Assert.Equal([home.Id], widgets.Current.SelectedPlaceIds);
        Assert.Equal(["Ben"], viewModel.SelectedContacts.Select(c => c.Title));

        viewModel.ResetContactSelectionCommand.Execute(null);
        Assert.Empty(widgets.Current.SelectedContactIds);
        Assert.Empty(viewModel.SelectedContacts);
        Assert.False(viewModel.ContactPicker.AllContacts[1].IsSelected);
    }

    [Fact]
    public async Task Settings_HideTheAreasOfDisabledFeatures()
    {
        _features.Disabled.UnionWith([FeatureNames.Contacts, FeatureNames.Lists]);
        var viewModel = new DashboardWidgetSettingsViewModel(
            new FakeDashboardWidgetSettingsService(),
            new DashboardViewModelTests.StubContactService([Contact("Anna")], null),
            TestFavorites.WithoutStoredContacts(new FakeDashboardWidgetSettingsService()),
            new DashboardViewModelTests.StubPlaceService([]),
            _features,
            new FakeAdminSession(),
            NullLogger<DashboardWidgetSettingsViewModel>.Instance);

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsContactsAvailable);
        Assert.True(viewModel.IsPlacesAvailable);
        Assert.True(viewModel.HasNoPlaces);
        Assert.Empty(viewModel.ContactPicker.AllContacts);
    }

    [Fact]
    public async Task Settings_RefuseToSaveWhileTheAdminTierIsLocked()
    {
        var widgets = new FakeDashboardWidgetSettingsService(new DashboardWidgetSettings { ContactFavoritesMigrated = true });
        var viewModel = new DashboardWidgetSettingsViewModel(
            widgets,
            new DashboardViewModelTests.StubContactService([Contact("Anna")], null),
            TestFavorites.WithoutStoredContacts(widgets),
            new DashboardViewModelTests.StubPlaceService([]),
            _features,
            new FakeAdminSession { IsAdminUnlocked = false },
            NullLogger<DashboardWidgetSettingsViewModel>.Instance);

        await viewModel.LoadCommand.ExecuteAsync(null);
        viewModel.ContactPicker.AllContacts[0].ToggleCommand.Execute(null);

        Assert.Equal(0, widgets.SaveCount);
    }

    // Markup

    [Fact]
    public void SettingsPage_UsesTheFixedSettingsSizes()
    {
        var page = Load("Views/DashboardWidgetSettingsPage.xaml");
        var merged = Assert.Single(page.Descendants(), e => e.Name.LocalName == "ResourceDictionary.MergedDictionaries");

        Assert.Contains(merged.Elements(), e => e.Name.LocalName == "SettingsSizes");
        Assert.True(Services.Security.AdminRoutes.Contains(Routes.DashboardWidgetSettings));
    }

    [Fact]
    public void SettingsPage_OffersNoLayoutChoiceAndNoInlineContactList()
    {
        var bindings = Load("Views/DashboardWidgetSettingsPage.xaml").Descendants()
            .SelectMany(e => e.Attributes()).Select(a => a.Value).ToList();

        Assert.DoesNotContain(bindings, b => b.Contains("LayoutGroup", StringComparison.Ordinal));
        Assert.DoesNotContain(bindings, b => b.Contains("ChoiceOptionsView", StringComparison.Ordinal));
        Assert.DoesNotContain("{Binding ContactOptions}", bindings);
        Assert.Contains("{Binding SelectedContacts}", bindings);
        Assert.Contains("{Binding PlaceOptions}", bindings);
        Assert.Contains("{Binding IsSelected, Mode=TwoWay}", bindings);
    }

    [Fact]
    public void MainPage_OrdersContactsThenPlacesThenOpenLists()
    {
        var elements = Load("Views/MainPage.xaml").Descendants().ToList();
        int IndexOf(string name) => elements.FindIndex(e => (string?)e.Attribute(X + "Name") == name);

        Assert.InRange(IndexOf("ContactsSection"), 0, IndexOf("PlacesSection") - 1);
        Assert.InRange(IndexOf("PlacesSection"), 0, IndexOf("ListsSection") - 1);
    }

    [Theory]
    [InlineData("Contacts")]
    [InlineData("Places")]
    [InlineData("Lists")]
    public void MainPage_SwitchesEverySectionBetweenListAndGrid(string section)
    {
        var elements = Load("Views/MainPage.xaml").Descendants().ToList();
        var list = Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == section + "List");
        var grid = Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == section + "Grid");

        Assert.Equal($"{{Binding {section}.IsList}}", (string?)list.Attribute("IsVisible"));
        Assert.Equal($"{{Binding {section}.IsGrid}}", (string?)grid.Attribute("IsVisible"));
        Assert.Equal($"{{Binding {section}.Rows}}", (string?)grid.Attribute("BindableLayout.ItemsSource"));
        Assert.Contains(grid.Descendants(), e => e.Name.LocalName == "UniformColumnGrid" && (string?)e.Attribute("ColumnCount") == "{Binding Columns}");
    }

    [Fact]
    public void ContactGridRows_PlaceTheirContactsSideBySideInEqualColumnsInsteadOfBindingColumnDefinitions()
    {
        var grid = Assert.Single(Load("Views/MainPage.xaml").Descendants(), e => (string?)e.Attribute(X + "Name") == "ContactsGrid");
        var row = Assert.Single(grid.Descendants(), e => e.Name.LocalName == "UniformColumnGrid");

        Assert.Equal("{Binding Columns}", (string?)row.Attribute("ColumnCount"));
        Assert.Equal("{Binding Contacts}", (string?)row.Attribute("BindableLayout.ItemsSource"));
        Assert.Contains(row.Descendants(), e => e.Name.LocalName == "ContactWidgetTile");
        // A bound string is not converted to column definitions on Android: all contacts would stack in one column.
        Assert.DoesNotContain(grid.Descendants(), e => (string?)e.Attribute("ColumnDefinitions") is not null);
    }

    [Fact]
    public void ContactGridTile_IsARoundAvatarWithNameAndCornerBadgeWithoutCardGroupOrLastCall()
    {
        var tile = Load("Controls/ContactWidgetTile.xaml").Descendants().ToList();
        var borders = tile.Where(e => e.Name.LocalName is "Border" or "Frame").ToList();

        var avatar = Assert.Single(borders);
        Assert.Equal("{StaticResource DashboardContactGridAvatarBorder}", (string?)avatar.Attribute("Style"));

        var texts = tile.Where(e => e.Name.LocalName == "Label").Select(e => (string?)e.Attribute("Text")).ToList();
        Assert.DoesNotContain("{Binding RoleText}", texts);
        Assert.DoesNotContain("{Binding LastCallText}", texts);
        var name = Assert.Single(tile, e => (string?)e.Attribute("Text") == "{Binding Name, Converter={StaticResource TileLabelText}}");
        Assert.Equal("Center", (string?)name.Attribute("HorizontalTextAlignment"));
        Assert.Equal("Start", (string?)name.Attribute("VerticalOptions"));
        Assert.Equal("1", (string?)name.Attribute("MaxLines"));
        Assert.Equal("TailTruncation", (string?)name.Attribute("LineBreakMode"));

        var press = Assert.Single(tile, e => e.Name.LocalName == "PressBehavior");
        Assert.Equal("{Binding CallCommand}", (string?)press.Attribute("Command"));
        Assert.Equal("{Binding OpenMenuCommand}", (string?)press.Attribute("LongPressCommand"));
        var badge = Assert.Single(tile, e => (string?)e.Attribute("Command") == "{Binding ToggleMenuCommand}" && e.Attribute("IsSeparate") is null);
        Assert.Equal("End", (string?)badge.Attribute("HorizontalOptions"));
        Assert.Equal("End", (string?)badge.Attribute("VerticalOptions"));
        Assert.Equal("{Binding MoreActionsDescription}", (string?)badge.Attribute("Description"));
    }

    [Fact]
    public void MainPage_ShowsTheEmptyStateOfTheOpenLists()
    {
        var section = Assert.Single(Load("Views/MainPage.xaml").Descendants(), e => (string?)e.Attribute(X + "Name") == "ListsSection");

        Assert.Equal("{Binding Lists.IsAvailable}", (string?)section.Attribute("IsVisible"));
        Assert.Contains(section.Descendants(), e => (string?)e.Attribute("IsVisible") == "{Binding Lists.HasNoOpenLists}");
    }

    [Fact]
    public void MainPage_OpensListsInAnOverlayWithCheckBoxesAndAClosingButton()
    {
        var overlay = Assert.Single(Load("Views/MainPage.xaml").Descendants(), e => (string?)e.Attribute(X + "Name") == "ListOverlay");
        var items = overlay.Descendants().ToList();

        Assert.Equal("{Binding Lists.IsOverlayOpen}", (string?)overlay.Attribute("IsVisible"));
        Assert.Null(overlay.Attribute("Grid.RowSpan"));
        Assert.Contains(items, e => e.Name.LocalName == "CheckBox" && (string?)e.Attribute("IsChecked") == "{Binding IsChecked, Mode=TwoWay}");
        Assert.Contains(items, e => (string?)e.Attribute("Command") == "{Binding Lists.CloseOverlayCommand}");
        Assert.Contains(items, e => (string?)e.Attribute("Command") == "{Binding Lists.OpenFullListCommand}");
    }

    [Fact]
    public void MainPage_OverlayHasAQuickAddRowAndAThemedBackdropAndGraysOutCheckedEntries()
    {
        var overlay = Assert.Single(Load("Views/MainPage.xaml").Descendants(), e => (string?)e.Attribute(X + "Name") == "ListOverlay");
        var items = overlay.Descendants().ToList();

        Assert.Equal("{StaticResource OverlayScrim}", (string?)overlay.Attribute("BackgroundColor"));
        var entry = Assert.Single(items, e => e.Name.LocalName == "Entry");
        Assert.Equal("{Binding Lists.NewItemText}", (string?)entry.Attribute("Text"));
        Assert.Equal("{Binding Lists.AddItemCommand}", (string?)entry.Attribute("ReturnCommand"));
        var add = Assert.Single(items, e => e.Name.LocalName == "Button" && (string?)e.Attribute("Command") == "{Binding Lists.AddItemCommand}");
        Assert.Equal("{StaticResource ButtonMinHeight}", (string?)add.Attribute("MinimumHeightRequest"));
        var trigger = Assert.Single(items, e => e.Name.LocalName == "DataTrigger" && (string?)e.Attribute("Binding") == "{Binding IsChecked}");
        Assert.Contains(trigger.Elements(), e => (string?)e.Attribute("Value") == "Strikethrough");
    }

    [Fact]
    public void ListWidget_ShowsThePreviewAndTheRemainingCount()
    {
        var bindings = Load("Controls/ListWidgetTile.xaml").Descendants().SelectMany(e => e.Attributes()).Select(a => a.Value).ToList();

        // The tile shows the preview as one comma-separated label (StringListConverter, Martin's commit b83245f).
        Assert.Contains("{Binding PreviewItems, Converter={StaticResource ListToString}}", bindings);
        Assert.Contains("{Binding RemainingText}", bindings);
        Assert.Contains("{Binding SummaryText}", bindings);
        Assert.Contains("{Binding OpenCommand}", bindings);
    }

    [Theory]
    [InlineData("Controls/ContactWidgetTile.xaml")]
    [InlineData("Controls/PlaceWidgetTile.xaml")]
    [InlineData("Controls/ListWidgetTile.xaml")]
    public void WidgetTiles_SetTheirContentExplicitly(string file)
    {
        Assert.Contains(Load(file).Root!.Elements(), e => e.Name.LocalName == "ContentView.Content");
    }

    private static XDocument Load(string file) => XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file));

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++)
        {
            await Task.Delay(10);
        }

        Assert.True(condition());
    }

    private static ListDetails Details(string title, ListType type, params (string Text, bool IsChecked)[] items)
    {
        var list = new List { Id = Guid.NewGuid(), Title = title, Type = type };
        return new ListDetails(
            list,
            items.Select((item, index) => new ListItem { Id = Guid.NewGuid(), ListId = list.Id, Text = item.Text, IsChecked = item.IsChecked, SortOrder = index }).ToList());
    }

    private DashboardContactsViewModel CreateContacts(IReadOnlyList<SocialContact> contacts, FakeDashboardWidgetSettingsService widgets) =>
        new(new DashboardViewModelTests.StubContactService(contacts, "1"), new PassThroughContactCache(new DashboardViewModelTests.StubContactService(contacts, "1")), new ContactFavoritesService(widgets, new DashboardViewModelTests.StubContactService(contacts, "1"), NullLogger<ContactFavoritesService>.Instance), _features, _phone, _navigation, _menus, widgets, _time, new FakeSettingsService(), new InlineUiDispatcher(), NullLogger<DashboardContactsViewModel>.Instance);

    private DashboardContactsViewModel CreateContacts(IReadOnlyList<SocialContact> contacts, FakeSettingsService settings)
    {
        var widgets = new FakeDashboardWidgetSettingsService();
        var service = new DashboardViewModelTests.StubContactService(contacts, "1");
        return new(service, new PassThroughContactCache(service), new ContactFavoritesService(widgets, service, NullLogger<ContactFavoritesService>.Instance), _features, _phone, _navigation, _menus, widgets, _time, settings, new InlineUiDispatcher(), NullLogger<DashboardContactsViewModel>.Instance);
    }

    [Theory]
    [InlineData(TextScale.ExtraSmall, 5)]
    [InlineData(TextScale.Small, 5)]
    [InlineData(TextScale.Normal, 4)]
    [InlineData(TextScale.Large, 3)]
    [InlineData(TextScale.ExtraLarge, 2)]
    public async Task Contacts_InTheGrid_FollowTheColumnCountOfTheTextSize(TextScale scale, int columns)
    {
        var settings = new FakeSettingsService();
        settings.Save(new AppSettings { TextScale = scale });
        var section = CreateContacts([Contact("A"), Contact("B"), Contact("C"), Contact("D"), Contact("E"), Contact("F")], settings);

        await section.LoadCommand.ExecuteAsync(null);

        Assert.Equal(columns, section.ContactGridColumns);
        Assert.Equal((int)Math.Ceiling(6d / columns), section.Rows.Count);
        Assert.All(section.Rows, row => Assert.Equal(columns, row.Columns));
        Assert.All(section.Rows, row => Assert.InRange(row.Contacts.Count, 1, columns));
        Assert.Equal(["A", "B", "C", "D", "E", "F"], section.Rows.SelectMany(r => r.Contacts).Select(c => c.Name));
    }

    [Fact]
    public async Task Contacts_InTheGrid_RearrangeLiveWhenTheTextSizeChanges()
    {
        var settings = new FakeSettingsService();
        var section = CreateContacts([Contact("A"), Contact("B"), Contact("C"), Contact("D")], settings);
        await section.LoadCommand.ExecuteAsync(null);
        section.Activate();
        Assert.Single(section.Rows);

        settings.Save(new AppSettings { TextScale = TextScale.ExtraLarge });

        Assert.Equal(2, section.ContactGridColumns);
        Assert.Equal(["A", "B"], section.Rows[0].Contacts.Select(c => c.Name));
        Assert.All(section.Rows, row => Assert.Equal(2, row.Columns));

        settings.Save(new AppSettings { TextScale = TextScale.ExtraSmall });

        Assert.Equal(5, section.ContactGridColumns);
        Assert.Single(section.Rows);

        section.Deactivate();
        settings.Save(new AppSettings { TextScale = TextScale.ExtraLarge });
        Assert.Equal(5, section.ContactGridColumns);

        section.Activate();
        Assert.Equal(2, section.ContactGridColumns);
        Assert.Equal(2, section.Rows.Count);
    }

    private DashboardListsViewModel CreateLists(FakeDashboardWidgetSettingsService widgets) =>
        new(_listService, _features, _navigation, widgets, _menus, new FakeSettingsService(), new InlineUiDispatcher(), NullLogger<DashboardListsViewModel>.Instance);

    private static SocialContact Contact(
        string name,
        ContactImportance importance = ContactImportance.Unmarked,
        DateTime? lastCalled = null,
        bool isActive = true) =>
        new() { Id = Guid.NewGuid(), DisplayName = name, Importance = importance, LastCalledAtUtc = lastCalled, IsActive = isActive };

    private static Place Place(string name, PlaceIcon icon, int visits = 0, bool withPosition = true) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            Icon = icon,
            VisitCount = visits,
            Latitude = withPosition ? 48.2 : null,
            Longitude = withPosition ? 16.4 : null
        };
}
