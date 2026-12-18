using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Navigation;
using Erinnerfant.Services.Phone;
using Erinnerfant.Services.Security;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>The contacts page of the user (issue #119).</summary>
public sealed class Issue119ContactBookViewModelTests
{
    private readonly FakeContactBookService _book = new();
    private readonly FakeSettingsService _settings = new();
    private readonly FakePhoneCallLauncher _launcher = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeNavigation _navigation = new();

    public Issue119ContactBookViewModelTests()
    {
        _book.Contents = new ContactBookContents(
            [
                new ContactBookGroup(ContactGroup.Family, [App("anna", "Anna Berger", ContactGroup.Family, "0664 1234567")]),
                new ContactBookGroup(ContactGroup.Friends, [App("bernd", "Bernd Huber", ContactGroup.Friends, "0699 7654321", "01 5550123")])
            ],
            [
                Other("clara", "Clara Maier", "0676 1112223"),
                Other("nameless", "0650 9998887", "0650 9998887")
            ]);
    }

    [Fact]
    public async Task TheErinnerfantContacts_AreShownByGroup()
    {
        var vm = await LoadAsync();

        Assert.Equal(
            [ContactPresentation.GetGroupTitle(ContactGroup.Family), ContactPresentation.GetGroupTitle(ContactGroup.Friends)],
            vm.Sections.Select(s => s.Title));
        Assert.Equal("Anna Berger", Assert.Single(vm.Sections[0].Items).Title);
        Assert.Equal("[0664 1234567]", vm.Sections[0].Items[0].Detail);
        Assert.Equal(string.Format(AppResources.PhonebookNumbersFormat, 2), vm.Sections[1].Items[0].Detail);
        Assert.False(vm.HasNoAppContacts);
    }

    [Fact]
    public async Task TheOtherContacts_AreOnlyShownWhenTheAdminAllowsIt()
    {
        var vm = await LoadAsync();
        Assert.False(vm.ShowOthers);
        Assert.Empty(vm.Others);
        Assert.Equal([false], _book.Requested);

        _settings.Save(_settings.Current with { ShowOtherContacts = true });
        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.ShowOthers);
        Assert.Equal(["Clara Maier", "[0650 9998887]"], vm.Others.Select(o => o.Title));
        Assert.True(_book.Requested[^1]);
    }

    [Fact]
    public async Task AContactWithoutName_ShowsItsNumberOnce()
    {
        _settings.Save(_settings.Current with { ShowOtherContacts = true });
        var vm = await LoadAsync();

        var nameless = vm.Others.Single(o => o.Entry.DeviceContactId == "nameless");
        Assert.Equal("[0650 9998887]", nameless.Title);
        Assert.False(nameless.HasDetail);
    }

    [Fact]
    public async Task Search_FindsNamesAndNumbers_InGroupsAndOtherContacts()
    {
        _settings.Save(_settings.Current with { ShowOtherContacts = true });
        var vm = await LoadAsync();

        vm.SearchText = "bernd";
        Assert.Equal("Bernd Huber", Assert.Single(Assert.Single(vm.Sections).Items).Title);
        Assert.Empty(vm.Others);

        vm.SearchText = "0676 111";
        Assert.Empty(vm.Sections);
        Assert.Equal("Clara Maier", Assert.Single(vm.Others).Title);

        vm.SearchText = "Zacharias";
        Assert.True(vm.HasNoMatches);

        vm.SearchText = string.Empty;
        Assert.Equal(2, vm.Sections.Count);
        Assert.False(vm.HasNoMatches);
    }

    [Fact]
    public async Task WithoutAddressBookAccess_ItAsks_OnlyWhenTheButtonIsTapped()
    {
        _settings.Save(_settings.Current with { ShowOtherContacts = true });
        _book.HasReadAccess = false;
        var vm = await LoadAsync();

        Assert.True(vm.NeedsPermission);
        Assert.False(vm.HasNoOtherContacts);

        await vm.GrantAccessCommand.ExecuteAsync(null);

        Assert.False(vm.NeedsPermission);
    }

    [Fact]
    public async Task NoErinnerfantContacts_SaysSo()
    {
        _book.Contents = ContactBookContents.Empty;
        var vm = await LoadAsync();

        Assert.True(vm.HasNoAppContacts);
        Assert.Empty(vm.Sections);
    }

    [Fact]
    public async Task Tapping_AContactWithOneNumber_CallsIt()
    {
        var vm = await LoadAsync();

        await vm.Sections[0].Items[0].CallCommand.ExecuteAsync(null);

        Assert.Equal(["0664 1234567"], _launcher.Called);
    }

    [Fact]
    public async Task Tapping_AContactWithSeveralNumbers_LetsTheUserPick()
    {
        var vm = await LoadAsync();
        _dialogs.Choice = "[01 5550123]";

        await vm.Sections[1].Items[0].CallCommand.ExecuteAsync(null);

        Assert.Equal(["[0699 7654321]", "[01 5550123]"], _dialogs.LastOptions);
        Assert.Equal(["01 5550123"], _launcher.Called);
    }

    [Fact]
    public async Task AFailedCall_ShowsAMessage()
    {
        _launcher.Result = false;
        var vm = await LoadAsync();

        await vm.Sections[0].Items[0].CallCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.DialpadCallFailed, vm.ErrorMessage);
    }

    [Fact]
    public async Task Editing_IsOffByDefault()
    {
        var vm = await LoadAsync();

        Assert.False(vm.CanAdd);
        Assert.False(vm.Sections[0].Items[0].CanEdit);
        await vm.AddCommand.ExecuteAsync(null);
        await vm.Sections[0].Items[0].EditCommand.ExecuteAsync(null);
        Assert.Empty(_navigation.Pushed);
    }

    [Fact]
    public async Task WhenEditingIsAllowed_AddAndEditOpenTheEditor()
    {
        _settings.Save(_settings.Current with { AllowContactEditing = true });
        var vm = await LoadAsync();

        Assert.True(vm.CanAdd);
        Assert.True(vm.Sections[0].Items[0].CanEdit);
        await vm.AddCommand.ExecuteAsync(null);
        await vm.Sections[0].Items[0].EditCommand.ExecuteAsync(null);

        Assert.All(_navigation.Pushed, p => Assert.Equal(Routes.PhoneContactEdit, p.Route));
        Assert.Empty(_navigation.Pushed[0].Parameters!);
        Assert.Equal("anna", _navigation.Pushed[1].Parameters![PhoneContactEditViewModel.ContactIdParameter]);
    }

    [Fact]
    public async Task WithoutAnAddressBook_NothingCanBeEdited()
    {
        _settings.Save(_settings.Current with { AllowContactEditing = true });
        _book.CanEdit = false;
        var vm = await LoadAsync();

        Assert.False(vm.CanAdd);
    }

    [Fact]
    public async Task WhileActive_ChangedContactsAndSettingsAreShownAgain()
    {
        var vm = await LoadAsync();
        vm.Activate();

        _settings.Save(_settings.Current with { ShowOtherContacts = true });
        await WaitUntilAsync(() => vm.Others.Count == 2);
        Assert.Equal(2, vm.Others.Count);

        _book.Contents = ContactBookContents.Empty;
        _book.RaiseChanged();
        await WaitUntilAsync(() => vm.Sections.Count == 0);
        Assert.Empty(vm.Sections);

        vm.Deactivate();
        _book.Contents = new ContactBookContents([new ContactBookGroup(ContactGroup.Family, [App("anna", "Anna Berger", ContactGroup.Family, "0664 1234567")])], []);
        _book.RaiseChanged();
        Assert.Empty(vm.Sections);
    }

    /// <summary>Reloads after a change run off the UI thread (issue #146), so their result arrives shortly afterwards.</summary>
    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++)
        {
            await Task.Delay(10);
        }
    }

    private async Task<ContactBookViewModel> LoadAsync()
    {
        var vm = new ContactBookViewModel(
            _book,
            _settings,
            _launcher,
            _dialogs,
            _navigation,
            new BracketPhoneNumberFormatter(),
            new InlineUiDispatcher(),
            NullLogger<ContactBookViewModel>.Instance);
        await vm.LoadCommand.ExecuteAsync(null);
        return vm;
    }

    private static ContactBookEntry App(string id, string name, ContactGroup group, params string[] numbers) =>
        new(id, Guid.NewGuid(), name, numbers, group);

    private static ContactBookEntry Other(string id, string name, params string[] numbers) => new(id, null, name, numbers, null);
}

/// <summary>Creating, editing and deleting contacts from the contacts page without the admin PIN (issues #97, #119).</summary>
public sealed class Issue119PhoneContactEditTests
{
    private readonly FakeContactBookService _book = new();
    private readonly FakeSettingsService _settings = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeNavigation _navigation = new();

    public Issue119PhoneContactEditTests()
    {
        _settings.Save(_settings.Current with { AllowContactEditing = true });
        _book.Details["anna"] = new ContactBookContactDetails(
            new PhonebookContactDetails("anna", "Anna Berger", [new PhonebookNumber(3, "0664 1234567")]),
            ContactGroup.Family);
        _book.Details["bernd"] = new ContactBookContactDetails(
            new PhonebookContactDetails("bernd", "Bernd Huber", [new PhonebookNumber(7, "0699 7654321"), new PhonebookNumber(8, "01 5550123")]),
            null);
    }

    [Fact]
    public async Task ANewContact_NeedsAGroup_AndIsSavedWithIt()
    {
        var vm = await OpenAsync(null);

        Assert.True(vm.IsNew);
        Assert.False(vm.CanDelete);
        Assert.Equal(AppResources.PhoneContactNewTitle, vm.Title);
        Assert.Single(vm.Numbers);
        Assert.Equal(AppResources.PhoneContactGroupRequiredHint, vm.GroupChoices!.Hint);
        Assert.DoesNotContain(vm.GroupChoices.Options, o => o.IsSelected);
        Assert.DoesNotContain(vm.GroupChoices.Options, o => o.Title == AppResources.PhoneContactNoGroup);

        vm.Name = "Clara Maier";
        vm.Numbers[0].Number = "0676 1112223";
        vm.GroupChoices.Options.Single(o => o.Title == ContactPresentation.GetGroupTitle(ContactGroup.Friends)).SelectCommand.Execute(null);
        await vm.SaveCommand.ExecuteAsync(null);

        var (id, draft) = Assert.Single(_book.Saved);
        Assert.Null(id);
        Assert.Equal("Clara Maier", draft.DisplayName);
        Assert.Equal(ContactGroup.Friends, draft.Group);
        Assert.Equal(["0676 1112223"], draft.Numbers.Select(n => n.Number));
        Assert.Equal(1, _navigation.BackCount);
    }

    [Theory]
    [InlineData(ContactBookChangeStatus.GroupMissing, nameof(AppResources.PhoneContactGroupMissing))]
    [InlineData(ContactBookChangeStatus.PermissionDenied, nameof(AppResources.PhoneContactPermissionDenied))]
    [InlineData(ContactBookChangeStatus.NotFound, nameof(AppResources.PhoneContactNotFound))]
    [InlineData(ContactBookChangeStatus.Failed, nameof(AppResources.PhoneContactSaveFailed))]
    public async Task AFailedSave_SaysWhy_AndKeepsTheInput(ContactBookChangeStatus status, string message)
    {
        _book.SaveResult = new ContactBookSaveResult(status);
        var vm = await OpenAsync(null);
        vm.Name = "Clara";
        vm.Numbers[0].Number = "0676 1112223";

        await vm.SaveCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.ResourceManager.GetString(message), vm.ErrorMessage);
        Assert.Equal("Clara", vm.Name);
        Assert.Equal("0676 1112223", vm.Numbers[0].Number);
        Assert.Equal(0, _navigation.BackCount);
    }

    [Theory]
    [InlineData(PhonebookDraftError.NameMissing, nameof(AppResources.PhoneContactNameMissing))]
    [InlineData(PhonebookDraftError.NumberMissing, nameof(AppResources.PhoneContactNumberMissing))]
    [InlineData(PhonebookDraftError.NumberInvalid, nameof(AppResources.PhoneContactNumberInvalid))]
    public async Task AnIncompleteContact_SaysWhatIsMissing(PhonebookDraftError error, string message)
    {
        _book.SaveResult = new ContactBookSaveResult(ContactBookChangeStatus.Invalid, error);
        var vm = await OpenAsync(null);

        await vm.SaveCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.ResourceManager.GetString(message), vm.ErrorMessage);
    }

    [Fact]
    public async Task AContactThatReachedOnlyTheAddressBook_IsChangedOnTheNextSave()
    {
        _book.SaveResult = new ContactBookSaveResult(ContactBookChangeStatus.Failed, DeviceContactId: "new-1");
        var vm = await OpenAsync(null);

        await vm.SaveCommand.ExecuteAsync(null);
        _book.SaveResult = new ContactBookSaveResult(ContactBookChangeStatus.Done);
        await vm.SaveCommand.ExecuteAsync(null);

        Assert.Equal([null, "new-1"], _book.Saved.Select(s => s.Id));
        Assert.Equal(1, _navigation.BackCount);
    }

    [Fact]
    public async Task AnErinnerfantContact_KeepsAGroup()
    {
        var vm = await OpenAsync("anna");

        Assert.False(vm.IsNew);
        Assert.True(vm.CanDelete);
        Assert.Equal(AppResources.PhoneContactEditTitle, vm.Title);
        Assert.Equal(ContactPresentation.GetGroupTitle(ContactGroup.Family), vm.GroupChoices!.Options.Single(o => o.IsSelected).Title);
        Assert.DoesNotContain(vm.GroupChoices.Options, o => o.Title == AppResources.PhoneContactNoGroup);

        await vm.SaveCommand.ExecuteAsync(null);

        Assert.Equal(ContactGroup.Family, Assert.Single(_book.Saved).Draft.Group);
    }

    [Fact]
    public async Task AnotherContact_MayStayWithoutGroup_AndIsEditedNumberByNumber()
    {
        var vm = await OpenAsync("bernd");

        Assert.Equal(AppResources.PhoneContactNoGroup, vm.GroupChoices!.Options.Single(o => o.IsSelected).Title);
        Assert.Equal(AppResources.PhoneContactGroupOptionalHint, vm.GroupChoices.Hint);
        Assert.Equal([7L, 8L], vm.Numbers.Select(n => n.DataId!.Value));

        vm.Numbers[1].RemoveCommand.Execute(null);
        await vm.SaveCommand.ExecuteAsync(null);

        var (id, draft) = Assert.Single(_book.Saved);
        Assert.Equal("bernd", id);
        Assert.Null(draft.Group);
        Assert.Equal([7L], draft.Numbers.Select(n => n.DataId!.Value));
    }

    [Fact]
    public async Task RemovingTheLastNumber_LeavesAnEmptyField()
    {
        var vm = await OpenAsync(null);

        vm.Numbers[0].RemoveCommand.Execute(null);

        Assert.Equal(string.Empty, Assert.Single(vm.Numbers).Number);
    }

    [Fact]
    public async Task AContactThatIsGone_SaysSo_AndGoesBack()
    {
        await OpenAsync("gone");

        Assert.Equal(AppResources.PhoneContactNotFound, Assert.Single(_dialogs.Alerts).Message);
        Assert.Equal(1, _navigation.BackCount);
    }

    [Fact]
    public async Task WithoutTheAdminSwitch_TheEditorLeavesAgain()
    {
        _settings.Save(_settings.Current with { AllowContactEditing = false });

        var vm = await OpenAsync("anna");

        Assert.Equal(1, _navigation.BackCount);
        Assert.Equal(string.Empty, vm.Name);
    }

    [Theory]
    [InlineData("anna", nameof(AppResources.PhoneContactDeleteAppContactMessageFormat), "Anna Berger")]
    [InlineData("bernd", nameof(AppResources.PhoneContactDeleteMessageFormat), "Bernd Huber")]
    public async Task Delete_AsksInGerman_AndDeletesOnlyWhenConfirmed(string id, string message, string name)
    {
        var vm = await OpenAsync(id);

        _dialogs.ConfirmResult = false;
        await vm.DeleteCommand.ExecuteAsync(null);
        Assert.Empty(_book.Deleted);
        Assert.Equal(AppResources.PhoneContactDeleteTitle, _dialogs.LastConfirm!.Value.Title);
        Assert.Equal(string.Format(AppResources.ResourceManager.GetString(message)!, name), _dialogs.LastConfirm.Value.Message);
        Assert.Equal(AppResources.PhoneContactDeleteConfirm, _dialogs.LastConfirm.Value.Accept);

        _dialogs.ConfirmResult = true;
        await vm.DeleteCommand.ExecuteAsync(null);
        Assert.Equal([id], _book.Deleted);
        Assert.Equal(1, _navigation.BackCount);
    }

    [Fact]
    public async Task TheEmergencyContact_CannotBeDeleted()
    {
        _book.DeleteResult = ContactBookChangeStatus.Protected;
        var vm = await OpenAsync("anna");

        await vm.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(string.Format(AppResources.PhoneContactEmergencyProtectedFormat, "Anna Berger"), Assert.Single(_dialogs.Alerts).Message);
        Assert.Equal(0, _navigation.BackCount);
    }

    [Fact]
    public async Task AFailedDelete_ShowsAMessage_AndStays()
    {
        _book.DeleteResult = ContactBookChangeStatus.Failed;
        var vm = await OpenAsync("anna");

        await vm.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.PhoneContactDeleteFailed, vm.ErrorMessage);
        Assert.Equal(0, _navigation.BackCount);
    }

    private async Task<PhoneContactEditViewModel> OpenAsync(string? contactId)
    {
        var vm = new PhoneContactEditViewModel(_book, _settings, _navigation, _dialogs, NullLogger<PhoneContactEditViewModel>.Instance);
        vm.Initialize(contactId);
        await vm.LoadCommand.ExecuteAsync(null);
        return vm;
    }
}

/// <summary>The contacts page in the navigation (issue #119).</summary>
public sealed class Issue119ContactsNavigationTests
{
    [Fact]
    public void Contacts_CanBeChosenForTheBottomNavigation_ButIsOffByDefault()
    {
        Assert.Contains(BottomNavigationItem.Contacts, BottomNavigationMenu.AllItems);
        Assert.DoesNotContain(BottomNavigationItem.Contacts, BottomNavigationMenu.Default);
        Assert.Equal(Routes.ContactsTab, BottomNavigationMenu.GetRoute(BottomNavigationItem.Contacts));
        Assert.Equal(AppResources.NavContacts, BottomNavigationItemViewModel.TitleOf(BottomNavigationItem.Contacts));
        Assert.Equal("Kontakte", AppResources.NavContacts);
    }

    [Fact]
    public void AStoredChoiceWithContacts_IsReadBack()
    {
        var items = BottomNavigationMenu.Parse(
            BottomNavigationMenu.Format([BottomNavigationItem.Tasks, BottomNavigationItem.Contacts]),
            NullLogger.Instance);

        Assert.Equal([BottomNavigationItem.Tasks, BottomNavigationItem.Contacts], items);
    }

    [Fact]
    public void TheContactsPage_NeedsTheContactsFeature_ButNoAdminPin()
    {
        Assert.Equal(FeatureNames.Contacts, FeatureRoutes.GetRequiredFeature(Routes.ContactsTab));
        Assert.Equal(FeatureNames.Contacts, FeatureRoutes.GetRequiredFeature(Routes.PhoneContactEdit));
        Assert.False(AdminRoutes.RequiresAdmin(Routes.ContactsTab));
        Assert.False(AdminRoutes.RequiresAdmin(Routes.PhoneContactEdit));
        Assert.False(AdminRoutes.RequiresAdmin(Routes.PhoneTab));
    }

    [Fact]
    public void TheShellAndTheSideMenu_OfferTheContactsPage()
    {
        var shell = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Markup", "Shell", "AppShell.xaml.cs"));
        Assert.Contains("BottomNavigationItem.Contacts => CreateSection(AppResources.NavContacts, Routes.ContactsTab, typeof(ContactBookPage)", shell);

        var startup = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Markup", "Startup", "MauiProgram.cs"));
        Assert.Contains("AddTransient<ContactBookPage>()", startup);
        Assert.Contains("AddTransient<ContactBookViewModel>()", startup);
    }

    [Fact]
    public void TheContactsPage_ShowsSearch_Groups_AndTheOtherContactsOnlyWhenSwitchedOn()
    {
        var page = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Markup", "Views", "ContactBookPage.xaml"));
        var bindings = page.Descendants().SelectMany(e => e.Attributes()).Select(a => a.Value).ToList();

        Assert.Contains("{Binding SearchText}", bindings);
        // One virtualized list of headings, tiles and hints (issue #146).
        Assert.Contains("{Binding Rows}", bindings);
        Assert.Single(page.Descendants(), e => e.Name.LocalName == "CollectionView");
        Assert.Contains("{Binding CanAdd}", bindings);
        Assert.Contains("{Binding Item.CanEdit}", bindings);
        Assert.Contains("{Binding Item.CallCommand}", bindings);
    }
}
