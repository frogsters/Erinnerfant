using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Services.Contacts;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>The contact search of the start page settings (issue #42).</summary>
public sealed class ContactPickerSettingsTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private readonly FakeFeatureFlagService _features = new();
    private readonly FakeDashboardWidgetSettingsService _widgets = new();

    private sealed class NumberedContacts(IReadOnlyList<SocialContact> contacts, IReadOnlyDictionary<Guid, string> numbers) : IContactService
    {
        public Task<IReadOnlyList<SocialContact>> GetContactsAsync() => Task.FromResult(contacts);

        public Task<IReadOnlyList<ContactPhoneNumber>> GetAllPhoneNumbersAsync() =>
            Task.FromResult<IReadOnlyList<ContactPhoneNumber>>(numbers.Select(n => new ContactPhoneNumber { ContactId = n.Key, Number = n.Value }).ToList());

        public Task<SocialContactDetails?> GetContactAsync(Guid id) => throw new NotSupportedException();

        public Task<SocialContactDetails?> GetContactByDeviceIdAsync(string deviceContactId) => throw new NotSupportedException();

        public Task<SocialContact?> SaveFromAddressBookAsync(string deviceContactId, string displayName, IReadOnlyList<string> phoneNumbers, ContactGroup? group) =>
            throw new NotSupportedException();

        public Task SetGroupAsync(Guid id, ContactGroup? group) => throw new NotSupportedException();

        public Task SetImportanceAsync(Guid id, ContactImportance importance) => throw new NotSupportedException();

        public Task DeleteContactAsync(Guid id) => throw new NotSupportedException();
    }

    private static List<SocialContact> AddressBook(int count) => Enumerable.Range(1, count)
        .Select(i => new SocialContact
        {
            Id = Guid.NewGuid(),
            DisplayName = $"Kontakt {i:D3}",
            Group = i % 3 == 0 ? ContactGroup.Family : null,
            IsActive = true
        })
        .ToList();

    private async Task<DashboardWidgetSettingsViewModel> LoadAsync(IReadOnlyList<SocialContact> contacts, IReadOnlyDictionary<Guid, string>? numbers = null)
    {
        var viewModel = new DashboardWidgetSettingsViewModel(
            _widgets,
            new NumberedContacts(contacts, numbers ?? new Dictionary<Guid, string>()),
            TestFavorites.WithoutStoredContacts(_widgets),
            new DashboardViewModelTests.StubPlaceService([]),
            _features,
            new FakeAdminSession(),
            NullLogger<DashboardWidgetSettingsViewModel>.Instance);
        await viewModel.LoadCommand.ExecuteAsync(null);
        return viewModel;
    }

    private static XDocument Load(string file) => XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file));

    [Fact]
    public async Task WithoutAChoice_NoContactIsListedAndTheAutomaticChoiceIsExplained()
    {
        var viewModel = await LoadAsync(AddressBook(600));

        Assert.Empty(viewModel.SelectedContacts);
        Assert.True(viewModel.HasNoSelectedContacts);
        Assert.False(viewModel.HasSelectedContacts);
        Assert.True(viewModel.CanAddContacts);
        Assert.False(viewModel.HasNoContacts);
    }

    [Fact]
    public async Task WithoutContacts_NothingCanBeAdded()
    {
        var viewModel = await LoadAsync([]);

        Assert.True(viewModel.HasNoContacts);
        Assert.False(viewModel.CanAddContacts);
    }

    [Fact]
    public async Task TheSavedChoiceIsListedByName()
    {
        var contacts = AddressBook(600);
        _widgets.Save(new DashboardWidgetSettings { SelectedContactIds = new HashSet<Guid> { contacts[41].Id, contacts[7].Id } });

        var viewModel = await LoadAsync(contacts);

        Assert.Equal(["Kontakt 008", "Kontakt 042"], viewModel.SelectedContacts.Select(c => c.Title));
        Assert.True(viewModel.HasSelectedContacts);
    }

    [Fact]
    public async Task OpeningAndClosingTheSearch_ShowsAndHidesTheOverlayWithAnEmptySearch()
    {
        var viewModel = await LoadAsync(AddressBook(600));
        var picker = viewModel.ContactPicker;
        Assert.False(picker.IsOpen);

        picker.SearchText = "Kontakt 5";
        picker.OpenCommand.Execute(null);
        Assert.True(picker.IsOpen);
        Assert.Equal(string.Empty, picker.SearchText);
        Assert.Equal(ContactPickerSearch.MaxResults, picker.Results.Count);
        Assert.True(picker.HasMoreResults);

        picker.CloseCommand.Execute(null);
        Assert.False(picker.IsOpen);
    }

    [Fact]
    public async Task Searching_FindsContactsByNameGroupAndPhoneNumberInAnAddressBookOf600()
    {
        var contacts = AddressBook(600);
        var numbers = new Dictionary<Guid, string> { [contacts[299].Id] = "+43 664 9876543" };
        var viewModel = await LoadAsync(contacts, numbers);
        var picker = viewModel.ContactPicker;
        picker.OpenCommand.Execute(null);

        picker.SearchText = "kontakt 450";
        Assert.Equal(["Kontakt 450"], picker.Results.Select(c => c.Title));
        Assert.False(picker.HasMoreResults);
        Assert.False(picker.HasNoResults);

        picker.SearchText = "familie";
        Assert.Equal(ContactPickerSearch.MaxResults, picker.Results.Count);
        Assert.True(picker.HasMoreResults);

        picker.SearchText = "0664 987";
        Assert.Equal(["Kontakt 300"], picker.Results.Select(c => c.Title));
        Assert.Equal("Familie · +43 664 9876543", picker.Results[0].Detail);

        picker.SearchText = "gibt es nicht";
        Assert.True(picker.HasNoResults);
        Assert.Empty(picker.Results);
    }

    [Fact]
    public async Task TheClearButtonEmptiesTheSearchAndShowsEveryoneAgain()
    {
        var viewModel = await LoadAsync(AddressBook(600));
        var picker = viewModel.ContactPicker;

        Assert.False(picker.HasSearchText);
        picker.SearchText = "Kontakt 600";
        Assert.True(picker.HasSearchText);
        Assert.Single(picker.Results);

        picker.ClearSearchCommand.Execute(null);

        Assert.False(picker.HasSearchText);
        Assert.Equal(ContactPickerSearch.MaxResults, picker.Results.Count);
    }

    [Fact]
    public async Task Tapping_AddsAndRemovesAContactAndKeepsTheSearch()
    {
        var contacts = AddressBook(600);
        var viewModel = await LoadAsync(contacts);
        var picker = viewModel.ContactPicker;
        picker.OpenCommand.Execute(null);

        picker.SearchText = "Kontakt 600";
        picker.Results[0].ToggleCommand.Execute(null);
        picker.SearchText = "Kontakt 599";
        picker.Results[0].ToggleCommand.Execute(null);

        Assert.Equal("Kontakt 599", picker.SearchText);
        Assert.True(picker.IsOpen);
        Assert.Equal(["Kontakt 599", "Kontakt 600"], viewModel.SelectedContacts.Select(c => c.Title));
        Assert.Equal(new[] { contacts[598].Id, contacts[599].Id }.Order(), _widgets.Current.SelectedContactIds.Order());
        Assert.True(picker.Results[0].IsSelected);
        Assert.StartsWith("Kontakt 599, ausgewählt", picker.Results[0].AccessibleName, StringComparison.Ordinal);

        // The chosen row removes a contact again, and the search result shows it unchecked.
        viewModel.SelectedContacts[0].ToggleCommand.Execute(null);

        Assert.Equal(["Kontakt 600"], viewModel.SelectedContacts.Select(c => c.Title));
        Assert.Equal([contacts[599].Id], _widgets.Current.SelectedContactIds);
        Assert.False(picker.Results[0].IsSelected);
        Assert.StartsWith("Kontakt 599, nicht ausgewählt", picker.Results[0].AccessibleName, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RemovingTheLastContact_FallsBackToTheAutomaticChoice()
    {
        var contacts = AddressBook(10);
        _widgets.Save(new DashboardWidgetSettings { SelectedContactIds = new HashSet<Guid> { contacts[0].Id } });
        var viewModel = await LoadAsync(contacts);

        viewModel.SelectedContacts[0].ToggleCommand.Execute(null);

        Assert.True(viewModel.HasNoSelectedContacts);
        Assert.Empty(_widgets.Current.SelectedContactIds);
    }

    [Fact]
    public async Task InactiveContactsAreNotOffered()
    {
        var contacts = AddressBook(3);
        contacts[1].IsActive = false;

        var viewModel = await LoadAsync(contacts);

        Assert.Equal(["Kontakt 001", "Kontakt 003"], viewModel.ContactPicker.AllContacts.Select(c => c.Title));
    }

    // Markup

    [Fact]
    public void SettingsPage_ListsOnlyTheChosenContactsAndOffersAPlusAndASearchOverlay()
    {
        var page = Load("Views/DashboardWidgetSettingsPage.xaml");
        var elements = page.Descendants().ToList();
        var attributes = elements.SelectMany(e => e.Attributes()).Select(a => a.Value).ToList();

        Assert.Contains("{Binding SelectedContacts}", attributes);
        Assert.DoesNotContain("{Binding ContactOptions}", attributes);
        Assert.Contains("{Binding ContactPicker.OpenCommand}", attributes);

        var add = Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == "AddContactButton");
        Assert.Equal("{x:Static strings:AppResources.DashboardWidgetAddContact}", (string?)add.Attribute("SemanticProperties.Description"));
        Assert.Equal("{x:Static strings:AppResources.DashboardWidgetAddContactButton}", (string?)add.Attribute("Text"));

        var overlay = Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == "ContactPickerOverlay");
        Assert.Equal("{Binding IsOpen}", (string?)overlay.Attribute("IsVisible"));
        Assert.Equal("{StaticResource OverlayScrim}", (string?)overlay.Attribute("BackgroundColor"));
        Assert.Contains(overlay.Descendants(), e => e.Name.LocalName == "TapGestureRecognizer" && (string?)e.Attribute("Command") == "{Binding CloseCommand}");

        var results = Assert.Single(overlay.Descendants(), e => e.Name.LocalName == "CollectionView");
        Assert.Equal("{Binding Results}", (string?)results.Attribute("ItemsSource"));
        Assert.Contains(overlay.Descendants(), e => e.Name.LocalName == "Entry" && (string?)e.Attribute("Text") == "{Binding SearchText}");
        Assert.Contains(overlay.Descendants(), e => (string?)e.Attribute("Command") == "{Binding ClearSearchCommand}");
        Assert.Contains(overlay.Descendants(), e => (string?)e.Attribute("Command") == "{Binding CloseCommand}" && e.Name.LocalName == "Button");
    }

    [Fact]
    public void SettingsPage_HasNoPerWidgetColumnOrLayoutSetting()
    {
        var text = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Views/DashboardWidgetSettingsPage.xaml"));

        Assert.DoesNotContain("LayoutGroup", text, StringComparison.Ordinal);
        Assert.DoesNotContain("ChoiceOptionsView", text, StringComparison.Ordinal);
        Assert.DoesNotContain("DashboardWidgetLayout", text, StringComparison.Ordinal);
        Assert.DoesNotContain("DashboardWidgetLayout", File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind/Views/DashboardWidgetSettingsPage.xaml.cs")), StringComparison.Ordinal);
    }

    [Fact]
    public void SettingsPage_ClosesTheSearchWithTheBackButtonAndKeepsTheFixedSettingsSizes()
    {
        var codeBehind = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind/Views/DashboardWidgetSettingsPage.xaml.cs"));
        var page = Load("Views/DashboardWidgetSettingsPage.xaml");

        Assert.Contains("OnBackButtonPressed", codeBehind, StringComparison.Ordinal);
        Assert.Contains("ContactPicker.CloseCommand", codeBehind, StringComparison.Ordinal);
        Assert.Contains(page.Descendants(), e => e.Name.LocalName == "SettingsSizes");
    }
}
