using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>The two admin switches of the contacts page (issue #119): other contacts and editing, both off by default.</summary>
public sealed class Issue119ContactSettingsTests
{
    private readonly FakeSettingsService _settings = new();
    private readonly FakeAdminSession _admin = new();

    [Fact]
    public void BothSwitches_AreOffByDefault()
    {
        var settings = AppSettingsStorage.FromStoredValues(_ => null, NullLogger.Instance);

        Assert.False(settings.ShowOtherContacts);
        Assert.False(settings.AllowContactEditing);
    }

    [Fact]
    public void BothSwitches_AreStoredAndRead()
    {
        var stored = AppSettingsStorage.ToStoredValues(new AppSettings(ShowOtherContacts: true, AllowContactEditing: true));

        var read = AppSettingsStorage.FromStoredValues(key => stored.TryGetValue(key, out var value) ? value : null, NullLogger.Instance);

        Assert.True(read.ShowOtherContacts);
        Assert.True(read.AllowContactEditing);
        Assert.Contains(AppSettingsStorage.ShowOtherContactsKey, stored.Keys);
        Assert.Contains(AppSettingsStorage.AllowContactEditingKey, stored.Keys);
    }

    [Fact]
    public async Task TheAdminPage_ShowsTheStoredValues_WithoutSaving()
    {
        _settings.Save(new AppSettings(AllowContactEditing: true));
        var saves = 0;
        _settings.Changed += (_, _) => saves++;
        var viewModel = Create();

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.False(viewModel.ShowOtherContacts);
        Assert.True(viewModel.AllowContactEditing);
        Assert.Equal(0, saves);
    }

    [Fact]
    public async Task TheAdminPage_SavesEachSwitchAtOnce()
    {
        var viewModel = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);

        viewModel.ShowOtherContacts = true;
        Assert.True(_settings.Current.ShowOtherContacts);
        Assert.False(_settings.Current.AllowContactEditing);

        viewModel.AllowContactEditing = true;
        viewModel.ShowOtherContacts = false;
        Assert.False(_settings.Current.ShowOtherContacts);
        Assert.True(_settings.Current.AllowContactEditing);
    }

    [Fact]
    public async Task TheSwitches_AreNotSaved_WhileTheAdminTierIsLocked()
    {
        var viewModel = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);
        _admin.IsAdminUnlocked = false;

        viewModel.AllowContactEditing = true;

        Assert.False(_settings.Current.AllowContactEditing);
    }

    [Fact]
    public void TheAdminPage_HasBothSwitches()
    {
        var page = XDocument.Load(System.IO.Path.Combine(AppContext.BaseDirectory, "Markup", "Views", "ContactsPage.xaml"));
        var bindings = page.Descendants().Where(e => e.Name.LocalName == "Switch").Select(e => (string?)e.Attribute("IsToggled")).ToList();

        Assert.Contains("{Binding ShowOtherContacts, Mode=TwoWay}", bindings);
        Assert.Contains("{Binding AllowContactEditing, Mode=TwoWay}", bindings);
    }

    private ContactsViewModel Create() => new(
        new DashboardViewModelTests.StubContactService([], null),
        new StubSync(),
        new FakeContactPermissionService(new FakeDeviceContactReader(), new FakeDeviceContactWriter()),
        new FakeNavigation(),
        _settings,
        _admin,
        NullLogger<ContactsViewModel>.Instance);

    private sealed class StubSync : IContactSyncService
    {
        public bool IsSupported => true;

        public bool HasAccess => false;

        public Task<ContactSyncResult> SyncAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new ContactSyncResult(ContactSyncStatus.NoAccess));
    }
}
