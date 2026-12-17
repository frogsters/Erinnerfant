using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Phone;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Dialing requests of other apps for the default phone app (issue #97).</summary>
public sealed class Issue97DialRequestTests
{
    [Theory]
    [InlineData(DialRequest.ActionDial, null, null, "")]
    [InlineData(DialRequest.ActionDial, "tel", "0664 123 45 67", "06641234567")]
    [InlineData(DialRequest.ActionView, "TEL", "+43 (1) 234-56", "+43123456")]
    [InlineData(DialRequest.ActionDial, "tel", "*100#", "*100#")]
    [InlineData(DialRequest.ActionDial, "tel", "0664123;phone-context=example.at", "0664123")]
    public void DialAndTelLinks_AreDialRequests(string action, string? scheme, string? part, string expected)
    {
        Assert.True(DialRequest.TryParse(action, scheme, part, out var number));
        Assert.Equal(expected, number);
    }

    [Theory]
    [InlineData(DialRequest.ActionView, null, null)]
    [InlineData(DialRequest.ActionView, "https", "//example.at")]
    [InlineData(DialRequest.ActionDial, "mailto", "a@example.at")]
    [InlineData("android.intent.action.MAIN", "tel", "0664")]
    [InlineData(null, null, null)]
    public void OtherIntents_AreNot(string? action, string? scheme, string? part)
    {
        Assert.False(DialRequest.TryParse(action, scheme, part, out var number));
        Assert.Equal(string.Empty, number);
    }

    [Fact]
    public void ToDialpadText_KeepsOnlyALeadingPlus_AndLimitsTheLength()
    {
        Assert.Equal("+4366", DialRequest.ToDialpadText("+43+66"));
        Assert.Equal(PhonebookValidation.MaxNumberLength, DialRequest.ToDialpadText(new string('1', 60)).Length);
    }

    [Fact]
    public void ThePendingRequest_IsTakenOnce_AndANewerOneWins()
    {
        var pending = new PendingDialCoordinator();
        var raised = 0;
        pending.DialRequested += (_, _) => raised++;

        pending.Request("0664 1");
        pending.Request("0664 2");

        Assert.Equal(2, raised);
        Assert.True(pending.HasPending);
        Assert.True(pending.TryTake(out var number));
        Assert.Equal("06642", number);
        Assert.False(pending.TryTake(out _));
        Assert.False(pending.HasPending);
    }

    [Fact]
    public void TheManifest_LetsMainActivityHandleDialRequests()
    {
        var activity = System.IO.File.ReadAllText(System.IO.Path.Combine(Issue97PhonebookTests.RepositoryRoot(), "Platforms", "Android", "MainActivity.cs"));

        Assert.Contains("[IntentFilter([Intent.ActionDial], Categories = [Intent.CategoryDefault])]", activity);
        Assert.Contains("DataScheme = \"tel\"", activity);
        Assert.Contains("ForwardDialRequest(intent);", activity);
    }
}

/// <summary>Shared setup of the phone page tests: an address book with Anna and Bernd.</summary>
public abstract class PhonePageTestBase
{
    private protected PhonePageTestBase()
    {
        Reader.Contacts.Add(new DeviceContact("anna", "Anna Berger", ["0664 1234567"]));
        Reader.Contacts.Add(new DeviceContact("bernd", "Bernd Huber", ["0699 7654321", "01 5550123"]));
        Permissions = new FakeContactPermissionService(Reader, Writer);
        Phonebook = new PhonebookService(Reader, Writer, Permissions, NullLogger<PhonebookService>.Instance);
    }

    private protected FakeDeviceContactReader Reader { get; } = new();

    private protected FakeDeviceContactWriter Writer { get; } = new();

    private protected FakeContactPermissionService Permissions { get; }

    private protected PhonebookService Phonebook { get; }

    private protected FakePhoneCallLauncher Launcher { get; } = new();

    private protected FakeDialogService Dialogs { get; } = new();

    private protected FakeNavigation Navigation { get; } = new();

    private protected DialpadViewModel CreateDialpad() =>
        new(Launcher, Phonebook, new BracketPhoneNumberFormatter(), NullLogger<DialpadViewModel>.Instance);

    private protected PhonebookViewModel CreatePhonebook() =>
        new(Phonebook, Launcher, Dialogs, Navigation, new BracketPhoneNumberFormatter(), new InlineUiDispatcher(), NullLogger<PhonebookViewModel>.Instance);
}

/// <summary>The dialpad of the phone page (issue #97).</summary>
public sealed class Issue97DialpadTests : PhonePageTestBase
{
    [Fact]
    public void Keys_TypeTheNumber_AndThePlusOnlyAtTheStart()
    {
        var vm = CreateDialpad();

        foreach (var key in new[] { "+", "4", "3", "+", "x", "12", "*", "#" })
        {
            vm.PressCommand.Execute(key);
        }

        Assert.Equal("+43*#", vm.Number);
        Assert.Equal("[+43*#]", vm.DisplayNumber);
        vm.BackspaceCommand.Execute(null);
        Assert.Equal("+43*", vm.Number);
        vm.ClearCommand.Execute(null);
        Assert.False(vm.HasNumber);
        Assert.Equal(string.Empty, vm.DisplayNumber);
    }

    [Fact]
    public void TheNumber_StopsAtTheMaximumLength()
    {
        var vm = CreateDialpad();
        for (var i = 0; i < PhonebookValidation.MaxNumberLength + 5; i++)
        {
            vm.PressCommand.Execute("1");
        }

        Assert.Equal(PhonebookValidation.MaxNumberLength, vm.Number.Length);
    }

    [Fact]
    public async Task TypedDigits_SuggestMatchingContacts_AndAFullNumberShowsItsName()
    {
        var vm = CreateDialpad();
        await vm.LoadAsync();

        vm.SetNumber("123");
        Assert.True(vm.HasSuggestions);
        Assert.Equal(["Anna Berger", "Bernd Huber"], vm.Suggestions.Select(s => s.Name));
        Assert.Equal("01 5550123", vm.Suggestions[1].Number);

        vm.SetNumber("0699");
        var suggestion = Assert.Single(vm.Suggestions);
        suggestion.PickCommand.Execute(null);

        Assert.Equal("06997654321", vm.Number);
        Assert.Equal("Bernd Huber", vm.MatchedName);
        Assert.False(vm.HasSuggestions);
    }

    [Fact]
    public async Task WithoutContactAccess_TheDialpadStillWorks_AndDoesNotAsk()
    {
        Reader.HasAccess = false;
        var vm = CreateDialpad();

        await vm.LoadAsync();
        vm.SetNumber("0664");

        Assert.False(vm.HasSuggestions);
        Assert.Equal(0, Permissions.ReadRequests);
        Assert.Equal(0, Reader.ReadCount);
    }

    [Fact]
    public async Task Call_UsesTheSharedLauncher_AndReportsAFailure()
    {
        var vm = CreateDialpad();
        await vm.CallCommand.ExecuteAsync(null);
        Assert.Empty(Launcher.Called);

        vm.SetNumber("0664 1234567");
        await vm.CallCommand.ExecuteAsync(null);
        Assert.Equal(["06641234567"], Launcher.Called);
        Assert.False(vm.HasError);

        Launcher.Result = false;
        await vm.CallCommand.ExecuteAsync(null);
        Assert.Equal(AppResources.DialpadCallFailed, vm.ErrorMessage);

        vm.PressCommand.Execute("1");
        Assert.False(vm.HasError);
    }
}

/// <summary>The phonebook of the phone page (issue #97).</summary>
public sealed class Issue97PhonebookViewModelTests : PhonePageTestBase
{
    [Fact]
    public async Task Load_ListsTheContacts_WithTheirNumberOrHowMany()
    {
        var vm = CreatePhonebook();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["Anna Berger", "Bernd Huber"], vm.Entries.Select(e => e.Name));
        Assert.Equal("[0664 1234567]", vm.Entries[0].Detail);
        Assert.Equal(string.Format(AppResources.PhonebookNumbersFormat, 2), vm.Entries[1].Detail);
        Assert.False(vm.IsEmpty);
        Assert.False(vm.NeedsPermission);
    }

    [Fact]
    public async Task Search_FindsNamesAndNumbers()
    {
        var vm = CreatePhonebook();
        await vm.LoadCommand.ExecuteAsync(null);

        vm.SearchText = "huber";
        Assert.Equal(["Bernd Huber"], vm.Entries.Select(e => e.Name));

        vm.SearchText = "1234";
        Assert.Equal(["Anna Berger"], vm.Entries.Select(e => e.Name));

        vm.SearchText = "Zoe";
        Assert.Empty(vm.Entries);
        Assert.True(vm.HasNoMatches);
    }

    [Fact]
    public async Task WithoutAccess_ItAsks_OnlyWhenTheButtonIsTapped()
    {
        Reader.HasAccess = false;
        Permissions.GrantRead = false;
        var vm = CreatePhonebook();

        await vm.LoadCommand.ExecuteAsync(null);
        Assert.True(vm.NeedsPermission);
        Assert.False(vm.IsEmpty);
        Assert.Equal(0, Permissions.ReadRequests);

        Permissions.GrantRead = true;
        await vm.GrantAccessCommand.ExecuteAsync(null);

        Assert.Equal(1, Permissions.ReadRequests);
        Assert.False(vm.NeedsPermission);
        Assert.Equal(2, vm.Entries.Count);
    }

    [Fact]
    public async Task AnEmptyAddressBook_SaysSo()
    {
        Reader.Contacts.Clear();
        var vm = CreatePhonebook();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.IsEmpty);
        Assert.False(vm.HasNoMatches);
    }

    [Fact]
    public async Task Calling_AContactWithOneNumber_CallsIt()
    {
        var vm = CreatePhonebook();
        await vm.LoadCommand.ExecuteAsync(null);

        await vm.Entries[0].CallCommand.ExecuteAsync(null);

        Assert.Equal(["0664 1234567"], Launcher.Called);
        Assert.Empty(Dialogs.LastOptions);
    }

    [Fact]
    public async Task Calling_AContactWithSeveralNumbers_LetsTheUserPick()
    {
        var vm = CreatePhonebook();
        await vm.LoadCommand.ExecuteAsync(null);

        Dialogs.Choice = "[01 5550123]";
        await vm.Entries[1].CallCommand.ExecuteAsync(null);
        Assert.Equal(["[0699 7654321]", "[01 5550123]"], Dialogs.LastOptions);
        Assert.Equal(["01 5550123"], Launcher.Called);

        Dialogs.Choice = null;
        await vm.Entries[1].CallCommand.ExecuteAsync(null);
        Assert.Single(Launcher.Called);
    }

    [Fact]
    public async Task AFailedCall_ShowsAMessage()
    {
        Launcher.Result = false;
        var vm = CreatePhonebook();
        await vm.LoadCommand.ExecuteAsync(null);

        await vm.Entries[0].CallCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.DialpadCallFailed, vm.ErrorMessage);
    }

    [Fact]
    public async Task AddAndOpen_GoToTheContactEditor()
    {
        var vm = CreatePhonebook();
        await vm.LoadCommand.ExecuteAsync(null);

        await vm.AddCommand.ExecuteAsync(null);
        await vm.Entries[1].OpenCommand.ExecuteAsync(null);

        Assert.Equal(2, Navigation.Pushed.Count);
        Assert.All(Navigation.Pushed, p => Assert.Equal(Routes.PhoneContactEdit, p.Route));
        Assert.Empty(Navigation.Pushed[0].Parameters!);
        Assert.Equal("bernd", Navigation.Pushed[1].Parameters![PhoneContactEditViewModel.ContactIdParameter]);
    }

    [Fact]
    public async Task WhileActive_AChangedPhonebookIsListedAgain()
    {
        var vm = CreatePhonebook();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.Activate();

        Reader.Contacts.Add(new DeviceContact("new-1", "Clara", ["0676 111222"]));
        await Phonebook.SaveAsync(null, new PhonebookContactDraft("Clara", [new PhonebookNumberDraft(null, "0676 111222")]));

        Assert.Contains(vm.Entries, e => e.Name == "Clara");

        vm.Deactivate();
        Reader.Contacts.Clear();
        await Phonebook.DeleteAsync("new-1");
        Assert.Contains(vm.Entries, e => e.Name == "Clara");
    }
}

/// <summary>Creating, editing and deleting contacts from the phone page without the admin PIN (issue #97).</summary>
public sealed class Issue97PhoneContactEditTests : PhonePageTestBase
{
    private PhoneContactEditViewModel CreateEditor(string? contactId)
    {
        var vm = new PhoneContactEditViewModel(Phonebook, Navigation, Dialogs, NullLogger<PhoneContactEditViewModel>.Instance);
        vm.Initialize(contactId);
        return vm;
    }

    [Fact]
    public async Task ANewContact_StartsEmpty_AndIsCreated()
    {
        var vm = CreateEditor(null);
        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.IsNew);
        Assert.False(vm.CanDelete);
        Assert.Equal(AppResources.PhoneContactNewTitle, vm.Title);
        Assert.Single(vm.Numbers);

        vm.Name = " Clara  Maier ";
        vm.Numbers[0].Number = "0676 111222";
        vm.AddNumberCommand.Execute(null);
        await vm.SaveCommand.ExecuteAsync(null);

        var created = Assert.Single(Writer.Created);
        Assert.Equal("Clara Maier", created.Name);
        Assert.Equal(["0676 111222"], created.Numbers);
        Assert.Equal(1, Navigation.BackCount);
    }

    [Theory]
    [InlineData("", "0664 1", nameof(AppResources.PhoneContactNameMissing))]
    [InlineData("Clara", "", nameof(AppResources.PhoneContactNumberMissing))]
    [InlineData("Clara", "abc", nameof(AppResources.PhoneContactNumberInvalid))]
    public async Task AnIncompleteContact_SaysWhatIsMissing(string name, string number, string message)
    {
        var vm = CreateEditor(null);
        await vm.LoadCommand.ExecuteAsync(null);
        vm.Name = name;
        vm.Numbers[0].Number = number;

        await vm.SaveCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.ResourceManager.GetString(message), vm.ErrorMessage);
        Assert.Empty(Writer.Created);
        Assert.Equal(0, Navigation.BackCount);
    }

    [Fact]
    public async Task WithoutWriteAccess_TheContactIsNotSaved()
    {
        Writer.HasWriteAccess = false;
        Permissions.GrantWrite = false;
        var vm = CreateEditor(null);
        await vm.LoadCommand.ExecuteAsync(null);
        vm.Name = "Clara";
        vm.Numbers[0].Number = "0676 111222";

        await vm.SaveCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.PhoneContactPermissionDenied, vm.ErrorMessage);
    }

    [Fact]
    public async Task AStoredContact_IsEdited_NumberByNumber()
    {
        Writer.Stored["bernd"] = new PhonebookContactDetails("bernd", "Bernd Huber", [new PhonebookNumber(7, "0699 7654321"), new PhonebookNumber(8, "01 5550123")]);
        var vm = CreateEditor("bernd");
        await vm.LoadCommand.ExecuteAsync(null);

        Assert.False(vm.IsNew);
        Assert.True(vm.CanDelete);
        Assert.Equal(AppResources.PhoneContactEditTitle, vm.Title);
        Assert.Equal("Bernd Huber", vm.Name);
        Assert.Equal([7L, 8L], vm.Numbers.Select(n => n.DataId!.Value));

        vm.Numbers[1].RemoveCommand.Execute(null);
        vm.Numbers[0].Number = "0699 7654322";
        await vm.SaveCommand.ExecuteAsync(null);

        var (id, plan) = Assert.Single(Writer.Applied);
        Assert.Equal("bernd", id);
        Assert.Null(plan.NewDisplayName);
        Assert.Equal([8L], plan.Removed);
        Assert.Equal(1, Navigation.BackCount);
    }

    [Fact]
    public async Task RemovingTheLastNumber_LeavesAnEmptyField()
    {
        var vm = CreateEditor(null);
        await vm.LoadCommand.ExecuteAsync(null);

        vm.Numbers[0].RemoveCommand.Execute(null);

        var field = Assert.Single(vm.Numbers);
        Assert.Equal(string.Empty, field.Number);
    }

    [Fact]
    public async Task AContactThatIsGone_SaysSo_AndGoesBack()
    {
        var vm = CreateEditor("gone");

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.PhoneContactNotFound, Assert.Single(Dialogs.Alerts).Message);
        Assert.Equal(1, Navigation.BackCount);
    }

    [Fact]
    public async Task Delete_AsksInGerman_AndDeletesOnlyWhenConfirmed()
    {
        Writer.Stored["anna"] = new PhonebookContactDetails("anna", "Anna Berger", [new PhonebookNumber(3, "0664 1234567")]);
        var vm = CreateEditor("anna");
        await vm.LoadCommand.ExecuteAsync(null);

        Dialogs.ConfirmResult = false;
        await vm.DeleteCommand.ExecuteAsync(null);
        Assert.Empty(Writer.Deleted);
        Assert.Equal(AppResources.PhoneContactDeleteTitle, Dialogs.LastConfirm!.Value.Title);
        Assert.Equal(string.Format(AppResources.PhoneContactDeleteMessageFormat, "Anna Berger"), Dialogs.LastConfirm.Value.Message);
        Assert.Equal(AppResources.PhoneContactDeleteConfirm, Dialogs.LastConfirm.Value.Accept);

        Dialogs.ConfirmResult = true;
        await vm.DeleteCommand.ExecuteAsync(null);
        Assert.Equal(["anna"], Writer.Deleted);
        Assert.Equal(1, Navigation.BackCount);
    }

    [Fact]
    public async Task AFailedDelete_ShowsAMessage_AndStays()
    {
        Writer.Stored["anna"] = new PhonebookContactDetails("anna", "Anna Berger", [new PhonebookNumber(3, "0664 1234567")]);
        Writer.ThrowOnWrite = true;
        var vm = CreateEditor("anna");
        await vm.LoadCommand.ExecuteAsync(null);

        await vm.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.PhoneContactDeleteFailed, vm.ErrorMessage);
        Assert.Equal(0, Navigation.BackCount);
    }

    [Fact]
    public void TheEditor_IsNoAdminPage()
    {
        Assert.False(Erinnerfant.Services.Security.AdminRoutes.RequiresAdmin(Routes.PhoneContactEdit));
        Assert.False(Erinnerfant.Services.Security.AdminRoutes.RequiresAdmin(Routes.PhoneTab));
    }
}

/// <summary>The phone page around dialpad and phonebook (issue #97).</summary>
public sealed class Issue97PhoneViewModelTests : PhonePageTestBase
{
    private readonly FakeDefaultDialerService _dialer = new();
    private readonly PendingDialCoordinator _pending = new();

    private PhoneViewModel CreatePhone() => new(
        CreateDialpad(), CreatePhonebook(), _dialer, _pending, new InlineUiDispatcher(), NullLogger<PhoneViewModel>.Instance);

    [Fact]
    public async Task TheBanner_ShowsUntilErinnerfantIsTheDefaultPhoneApp()
    {
        var vm = CreatePhone();
        vm.Activate();
        await vm.LoadCommand.ExecuteAsync(null);
        Assert.True(vm.ShowDefaultDialerBanner);

        await vm.RequestDefaultDialerCommand.ExecuteAsync(null);

        Assert.Equal(1, _dialer.Requests);
        Assert.False(vm.ShowDefaultDialerBanner);
    }

    [Fact]
    public void TheBanner_IsHiddenWhereThereIsNoPhoneRole()
    {
        _dialer.IsSupported = false;
        var vm = CreatePhone();

        vm.Activate();

        Assert.False(vm.ShowDefaultDialerBanner);
    }

    [Fact]
    public async Task ADeclinedRequest_KeepsTheBanner()
    {
        _dialer.GrantOnRequest = false;
        var vm = CreatePhone();
        vm.Activate();

        await vm.RequestDefaultDialerCommand.ExecuteAsync(null);

        Assert.True(vm.ShowDefaultDialerBanner);
        Assert.False(vm.HasError);
    }

    [Fact]
    public void ModeButtons_SwitchBetweenDialpadAndPhonebook()
    {
        var vm = CreatePhone();
        Assert.True(vm.IsDialpadMode);

        vm.ShowPhonebookCommand.Execute(null);
        Assert.True(vm.IsPhonebookMode);

        vm.ShowDialpadCommand.Execute(null);
        Assert.False(vm.IsPhonebookMode);
    }

    [Fact]
    public void AWaitingDialRequest_IsShownOnTheDialpad()
    {
        _pending.Request("tel-less 0664 99");
        var vm = CreatePhone();
        vm.ShowPhonebookCommand.Execute(null);

        vm.Activate();

        Assert.True(vm.IsDialpadMode);
        Assert.Equal("066499", vm.Dialpad.Number);
        Assert.False(_pending.HasPending);
    }

    [Fact]
    public void ADialRequestWhileShown_IsTakenAtOnce_ButNotAfterLeaving()
    {
        var vm = CreatePhone();
        vm.Activate();

        _pending.Request("0664 1");
        Assert.Equal("06641", vm.Dialpad.Number);

        vm.Deactivate();
        _pending.Request("0664 2");
        Assert.Equal("06641", vm.Dialpad.Number);
        Assert.True(_pending.HasPending);
    }
}
