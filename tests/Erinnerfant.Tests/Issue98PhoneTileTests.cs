using Erinnerfant.Models;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

internal sealed class FakeDeviceDialerLauncher : IDeviceDialerLauncher
{
    public int Opened { get; private set; }

    public bool Result { get; set; } = true;

    public Exception? Failure { get; set; }

    public int CallHistoryOpened { get; private set; }

    public Task<bool> OpenDialerAsync()
    {
        Opened++;
        return Failure is null ? Task.FromResult(Result) : Task.FromException<bool>(Failure);
    }

    public Task<bool> OpenCallHistoryAsync()
    {
        CallHistoryOpened++;
        return Failure is null ? Task.FromResult(Result) : Task.FromException<bool>(Failure);
    }
}

/// <summary>The optional phone tile at the end of the contacts section of the start page (issues #97, #98).</summary>
public sealed class Issue98PhoneTileTests
{
    private readonly WidgetActionMenuViewModel _menus = new();
    private readonly FakeKioskService _kiosk = new();
    private readonly FakeDeviceDialerLauncher _dialer = new();
    private readonly FakeDashboardWidgetSettingsService _widgets = new();
    private readonly FakeFeatureFlagService _features = new();
    private readonly FakeExternalAppPolicy _policy;
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 14, 9, 0, 0, TimeSpan.Zero));

    public Issue98PhoneTileTests()
    {
        _policy = new FakeExternalAppPolicy(_kiosk);
    }

    [Fact]
    public void Setting_IsOffByDefault()
    {
        Assert.False(new DashboardWidgetSettings().ShowPhoneTile);
        Assert.False(DashboardWidgetSettingsStorage.FromStoredValues(_ => null, NullLogger.Instance).ShowPhoneTile);
    }

    [Fact]
    public void Setting_SurvivesStoringAndReading()
    {
        var stored = DashboardWidgetSettingsStorage.ToStoredValues(new DashboardWidgetSettings { ShowPhoneTile = true });

        var read = DashboardWidgetSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance);

        Assert.True(read.ShowPhoneTile);
    }

    [Fact]
    public void Setting_FallsBackToOffForAnInvalidStoredValue()
    {
        var read = DashboardWidgetSettingsStorage.FromStoredValues(
            key => key == DashboardWidgetSettingsStorage.ShowPhoneTileKey ? "vielleicht" : null,
            NullLogger.Instance);

        Assert.False(read.ShowPhoneTile);
    }

    [Fact]
    public async Task FlagOff_ShowsNoPhoneTile()
    {
        var section = Create(Contacts("Anna", "Ben"));

        await section.LoadCommand.ExecuteAsync(null);

        Assert.DoesNotContain(section.Contacts, c => c.IsPhoneTile);
        Assert.Equal(2, section.Contacts.Count);
    }

    [Fact]
    public async Task FlagOn_ShowsThePhoneTileLastWhateverTheContactOrder()
    {
        _widgets.Save(new DashboardWidgetSettings { ShowPhoneTile = true });
        var contacts = Contacts("Zora", "Anna", "Ben");
        contacts[0].Importance = ContactImportance.Heart;
        var section = Create(contacts);

        await section.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["Zora", "Anna", "Ben", "Telefon"], section.Contacts.Select(c => c.Name));
        Assert.True(section.Contacts[^1].IsPhoneTile);
        Assert.False(section.Contacts[^1].HasMenu);
        Assert.False(section.Contacts[^1].ShowsInitials);
    }

    [Fact]
    public async Task InTheKioskMode_ThePhoneTileIsHidden()
    {
        _widgets.Save(new DashboardWidgetSettings { ShowPhoneTile = true });
        _kiosk.LockState = KioskLockState.Pinned;
        var section = Create(Contacts("Anna"));

        await section.LoadCommand.ExecuteAsync(null);

        Assert.DoesNotContain(section.Contacts, c => c.IsPhoneTile);
    }

    [Fact]
    public async Task WhenTheKioskModeStartsLater_ThePhoneTileDisappearsWithoutReload()
    {
        _widgets.Save(new DashboardWidgetSettings { ShowPhoneTile = true });
        var section = Create(Contacts("Anna"));
        section.Activate();
        await section.LoadCommand.ExecuteAsync(null);
        Assert.Contains(section.Contacts, c => c.IsPhoneTile);

        _kiosk.LockState = KioskLockState.Pinned;
        _policy.Raise();

        Assert.DoesNotContain(section.Contacts, c => c.IsPhoneTile);
        section.Deactivate();
        Assert.Equal(0, _policy.Subscribers);
    }

    [Fact]
    public async Task ThePhoneTileOnItsOwn_StillShowsTheSection()
    {
        _widgets.Save(new DashboardWidgetSettings { ShowPhoneTile = true });
        var section = Create([]);

        await section.LoadCommand.ExecuteAsync(null);

        Assert.True(section.IsAvailable);
        Assert.Single(section.Contacts);
    }

    [Fact]
    public async Task WhenTheLastRowIsFull_ThePhoneTileStandsAloneInTheLastColumnOfANewRow()
    {
        _widgets.Save(new DashboardWidgetSettings { ShowPhoneTile = true });
        var columns = Create([]).GridColumnCount;
        var section = Create(Contacts(Enumerable.Range(0, columns).Select(i => $"K{i:00}").ToArray()));

        await section.LoadCommand.ExecuteAsync(null);

        Assert.Equal(2, section.Rows.Count);
        Assert.Equal(columns, section.Rows[0].Contacts.Count);
        var last = section.Rows[1];
        Assert.True(Assert.Single(last.Contacts).IsPhoneTile);
        Assert.Equal(columns - 1, last.FirstColumn);
    }

    [Fact]
    public async Task WhenTheLastRowHasRoom_ThePhoneTileFollowsTheContacts()
    {
        _widgets.Save(new DashboardWidgetSettings { ShowPhoneTile = true });
        var section = Create(Contacts("Anna", "Ben"));

        await section.LoadCommand.ExecuteAsync(null);

        var row = Assert.Single(section.Rows);
        Assert.Equal(["Anna", "Ben", "Telefon"], row.Contacts.Select(c => c.Name));
        Assert.Equal(0, row.FirstColumn);
    }

    [Fact]
    public async Task TappingTheTile_OpensTheDeviceDialer()
    {
        _widgets.Save(new DashboardWidgetSettings { ShowPhoneTile = true });
        var section = Create(Contacts("Anna"));
        await section.LoadCommand.ExecuteAsync(null);

        await section.Contacts[^1].CallCommand.ExecuteAsync(null);

        Assert.Equal(1, _dialer.Opened);
        Assert.False(section.HasError);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WhenTheDialerCannotOpen_ThePageShowsAMessageAndDoesNotCrash(bool throws)
    {
        _widgets.Save(new DashboardWidgetSettings { ShowPhoneTile = true });
        _dialer.Result = false;
        _dialer.Failure = throws ? new InvalidOperationException("kein Telefon") : null;
        var section = Create(Contacts("Anna"));
        await section.LoadCommand.ExecuteAsync(null);

        await section.Contacts[^1].CallCommand.ExecuteAsync(null);

        Assert.True(section.HasError);
    }

    [Fact]
    public void RowLayout_WithoutClosingTile_ChunksTheTiles()
    {
        var rows = DashboardTileRowLayout.Arrange<string>(["a", "b", "c"], null, 2);

        Assert.Equal([2, 1], rows.Select(r => r.Tiles.Count));
        Assert.All(rows, r => Assert.Equal(0, r.FirstColumn));
    }

    [Fact]
    public void RowLayout_ClosingTileOnItsOwn_StandsInTheLastColumn()
    {
        var rows = DashboardTileRowLayout.Arrange<string>([], "tel", 4);

        var row = Assert.Single(rows);
        Assert.Equal(["tel"], row.Tiles);
        Assert.Equal(3, row.FirstColumn);
    }

    [Fact]
    public void RowLayout_ForOneColumn_PutsTheClosingTileInItsOwnRow()
    {
        var rows = DashboardTileRowLayout.Arrange<string>(["a"], "tel", 1);

        Assert.Equal(2, rows.Count);
        Assert.Equal(0, rows[1].FirstColumn);
        Assert.Equal(["tel"], rows[1].Tiles);
    }

    [Fact]
    public async Task AdminSetting_ShowsTheStoredValueAndSavesAChangeAtOnce()
    {
        _widgets.Save(new DashboardWidgetSettings { ShowPhoneTile = true });
        var saves = _widgets.SaveCount;
        var viewModel = CreateAdmin(new FakeAdminSession());

        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.True(viewModel.ShowPhoneTile);
        Assert.Equal(saves, _widgets.SaveCount);

        viewModel.ShowPhoneTile = false;

        Assert.False(_widgets.Current.ShowPhoneTile);
    }

    [Fact]
    public async Task AdminSetting_IsNotSavedWhileTheAdminTierIsLocked()
    {
        var viewModel = CreateAdmin(new FakeAdminSession { IsAdminUnlocked = false });
        await viewModel.LoadCommand.ExecuteAsync(null);
        var saves = _widgets.SaveCount;

        viewModel.ShowPhoneTile = true;

        Assert.Equal(saves, _widgets.SaveCount);
        Assert.False(_widgets.Current.ShowPhoneTile);
    }

    private DashboardWidgetSettingsViewModel CreateAdmin(FakeAdminSession session) =>
        new(
            _widgets,
            new DashboardViewModelTests.StubContactService([], null),
            new DashboardViewModelTests.StubPlaceService([]),
            _features,
            session,
            NullLogger<DashboardWidgetSettingsViewModel>.Instance);

    private DashboardContactsViewModel Create(IReadOnlyList<SocialContact> contacts)
    {
        var service = new DashboardViewModelTests.StubContactService(contacts, "1");
        return new(service, new PassThroughContactCache(service), _features, new FakePhoneCallLauncher(), new FakeNavigation(), _menus, _widgets, _time, _dialer, _policy, new FakeSettingsService(), new InlineUiDispatcher(), NullLogger<DashboardContactsViewModel>.Instance);
    }

    private static List<SocialContact> Contacts(params string[] names) =>
        names.Select(n => new SocialContact { Id = Guid.NewGuid(), DisplayName = n, IsActive = true }).ToList();
}
