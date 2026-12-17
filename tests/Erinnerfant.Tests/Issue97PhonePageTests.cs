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

/// <summary>The phone page around the dialpad (issues #97, #119).</summary>
public sealed class Issue97PhoneViewModelTests : PhonePageTestBase
{
    private readonly FakeDefaultDialerService _dialer = new();
    private readonly PendingDialCoordinator _pending = new();

    private readonly FakeFeatureFlagService _features = new();

    private PhoneViewModel CreatePhone() => new(
        CreateDialpad(), _dialer, _pending, _features, Navigation, new InlineUiDispatcher(), NullLogger<PhoneViewModel>.Instance);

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
    public async Task AllContacts_OpensTheContactsPage()
    {
        var vm = CreatePhone();
        vm.Activate();
        Assert.True(vm.CanOpenContacts);

        await vm.OpenContactsCommand.ExecuteAsync(null);

        Assert.Equal([Routes.ContactsTab], Navigation.Visited);
    }

    [Fact]
    public async Task WithoutTheContactsFeature_AllContactsIsHidden()
    {
        _features.Disabled.Add(Erinnerfant.Services.Features.FeatureNames.Contacts);
        var vm = CreatePhone();
        vm.Activate();

        await vm.OpenContactsCommand.ExecuteAsync(null);

        Assert.False(vm.CanOpenContacts);
        Assert.Empty(Navigation.Visited);
    }

    [Fact]
    public void AWaitingDialRequest_IsShownOnTheDialpad()
    {
        _pending.Request("tel-less 0664 99");
        var vm = CreatePhone();

        vm.Activate();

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

/// <summary>The markup of the phone page (issue #119).</summary>
public sealed class Issue119PhonePageMarkupTests
{
    private static readonly System.Xml.Linq.XNamespace Maui = "http://schemas.microsoft.com/dotnet/2021/maui";

    private static readonly System.Xml.Linq.XNamespace Xaml = "http://schemas.microsoft.com/winfx/2009/xaml";

    private static System.Xml.Linq.XDocument LoadPage(string name) =>
        System.Xml.Linq.XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", name + ".xaml"));

    [Fact]
    public void ThePhonePage_IsOnlyTheDialpad_WithAShortWayToAllContacts()
    {
        var page = LoadPage("PhonePage");
        var values = page.Descendants().SelectMany(e => e.Attributes()).Select(a => a.Value).ToList();

        Assert.DoesNotContain(values, v => v.Contains("Phonebook", StringComparison.Ordinal));
        Assert.DoesNotContain(values, v => v.Contains("IsDialpadMode", StringComparison.Ordinal));
        Assert.Contains("{Binding OpenContactsCommand}", values);
        Assert.Contains("{x:Static strings:AppResources.PhoneAllContactsButton}", values);
        Assert.Contains("{Binding Dialpad}", values);
        Assert.Equal("Alle Kontakte", AppResources.PhoneAllContactsButton);
    }

    [Fact]
    public void ThePhonePage_GivesEveryPartItsOwnRow()
    {
        var root = LoadPage("PhonePage").Root!.Element(Maui + "Grid")!;
        var rows = root.Elements().Select(e => (string?)e.Attribute("Grid.Row") ?? "0").ToList();

        Assert.Equal(rows.Count, rows.Distinct().Count());
        Assert.Equal(rows.Count, ((string)root.Attribute("RowDefinitions")!).Split(',').Length);
    }

    /// <summary>
    /// The cause of the overlapping phone page: bindings on the element that also changes its context resolve against the new
    /// context, so a visibility of the page bound there never applied and dialpad and phonebook were drawn on top of each other.
    /// </summary>
    [Theory]
    [MemberData(nameof(Pages))]
    public void AnElementThatChangesItsContext_OnlyBindsPropertiesOfTheNewOne(string name)
    {
        var offenders = new List<string>();
        foreach (var element in LoadPage(name).Descendants())
        {
            var context = (string?)element.Attribute("BindingContext");
            var dataType = ((string?)element.Attribute(Xaml + "DataType"))?.Split(':')[^1];
            if (context?.StartsWith("{Binding", StringComparison.Ordinal) != true || dataType is null
                || typeof(ViewModelBase).Assembly.GetType("Erinnerfant.ViewModels." + dataType) is not { } type)
            {
                continue;
            }

            offenders.AddRange(element.Attributes()
                .Where(a => a.Name.LocalName != "BindingContext")
                .Select(a => BindingPath(a.Value))
                .Where(path => path is not null && type.GetProperty(path) is null)
                .Select(path => $"{element.Name.LocalName}: {path} on {dataType}"));
        }

        Assert.Empty(offenders);
    }

    /// <summary>Gets the first property of a plain <c>{Binding}</c>, or <c>null</c> for anything else.</summary>
    private static string? BindingPath(string value)
    {
        var match = System.Text.RegularExpressions.Regex.Match(value, @"^\{Binding\s+(?:Path=)?(?<path>[A-Za-z_][A-Za-z0-9_]*)[^,}]*\}$");
        return match.Success ? match.Groups["path"].Value : null;
    }

    public static TheoryData<string> Pages()
    {
        var data = new TheoryData<string>();
        foreach (var file in Directory.GetFiles(Path.GetDirectoryName(EdgeToEdgeConfigurationTests.MarkupPath("Views", "PhonePage.xaml"))!, "*.xaml"))
        {
            data.Add(Path.GetFileNameWithoutExtension(file));
        }

        return data;
    }
}
