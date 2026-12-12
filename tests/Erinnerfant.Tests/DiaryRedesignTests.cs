using System.Xml.Linq;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.Photos;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Diary;
using Erinnerfant.Services.Photos;
using Erinnerfant.Services.Proactive;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Guards the diary redesign of issue #55: filters, entry types, accordion, callback and photo tiles.</summary>
public sealed class DiaryRedesignTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    private readonly FakeDataPoolService _pool = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 20, 0, 0, TimeSpan.Zero));
    private readonly FakeDiaryPhotos _photos = new();
    private readonly FakeThumbnails _thumbnails = new();
    private readonly FakePhoneCallLauncher _phone = new();
    private readonly DiaryTimelineViewModel _timeline;

    public DiaryRedesignTests()
    {
        _timeline = new DiaryTimelineViewModel(
            _pool, _time, NullLogger<DiaryTimelineViewModel>.Instance, _photos, _thumbnails, _phone, new DashboardViewModelTests.StubContactService([Contact], "0664 555"));
    }

    private static SocialContact Contact { get; } = new() { Id = Guid.NewGuid(), DisplayName = "Tochter" };

    [Theory]
    [InlineData(DiaryFilter.All, "all")]
    [InlineData(DiaryFilter.Calls, "calls")]
    [InlineData(DiaryFilter.Trips, "trips")]
    [InlineData(DiaryFilter.Notes, "notes")]
    [InlineData(DiaryFilter.Photos, "photos")]
    public void Filters_RoundTripTheirQueryValues(DiaryFilter filter, string value)
    {
        Assert.Equal(value, DiaryFilters.ToQueryValue(filter));
        Assert.True(DiaryFilters.TryParse(value.ToUpperInvariant(), out var parsed));
        Assert.Equal(filter, parsed);
        Assert.Equal($"//{Routes.Diary}?filter={value}", DiaryFilters.CreateLocation(filter));
    }

    [Fact]
    public void Filters_UnknownValue_FallsBackToAll()
    {
        Assert.False(DiaryFilters.TryParse("xbox", out var parsed));
        Assert.Equal(DiaryFilter.All, parsed);
    }

    [Fact]
    public void FilterChips_AreAlleTelefonateFahrtenNotizenFotos_WithAlleSelected()
    {
        Assert.Equal(new[] { "Alle", "Telefonate", "Fahrten", "Notizen", "Fotos" }, _timeline.FilterChips.Select(c => c.Label));
        Assert.Equal(DiaryFilter.All, Assert.Single(_timeline.FilterChips, c => c.IsSelected).Filter);
    }

    [Fact]
    public async Task FilterChip_ShowsOnlyItsKindOnTheSamePage()
    {
        AddCall(10, "0664 1", null);
        AddTrip(12, "Billa");
        _pool.Add(Today, "Kuchen gebacken", 15);

        await _timeline.FilterChips.Single(c => c.Filter == DiaryFilter.Trips).SelectCommand.ExecuteAsync(null);

        Assert.Equal(DiaryEntryKind.Trip, Assert.Single(_timeline.Entries).Kind);
        Assert.True(Assert.Single(_timeline.FilterChips, c => c.IsSelected).Filter == DiaryFilter.Trips);
    }

    [Fact]
    public void DayWithFewPhotos_FormsOneTile()
    {
        var grouping = DiaryPhotoGrouper.Group(Photos(Today, 8, 13, 19));

        var tile = Assert.Single(grouping.Groups);
        Assert.Null(tile.Part);
        Assert.Equal(3, tile.Photos.Count);
        Assert.False(grouping.HasMore);
    }

    [Fact]
    public void DayWithManyPhotos_IsSplitIntoMorningAfternoonAndEvening()
    {
        var grouping = DiaryPhotoGrouper.Group(Photos(Today, 8, 9, 13, 14, 19, 20));

        Assert.Equal(new DiaryDayPart?[] { DiaryDayPart.Morning, DiaryDayPart.Afternoon, DiaryDayPart.Evening }, grouping.Groups.Select(g => g.Part));
        Assert.All(grouping.Groups, g => Assert.Equal(2, g.Photos.Count));
    }

    [Fact]
    public void ManyTiles_AreCappedAtNineNewestWithTheMoreHint()
    {
        var photos = Enumerable.Range(0, 5).SelectMany(d => Photos(Today.AddDays(-d), 8, 9, 13, 14, 19, 20)).ToList();

        var grouping = DiaryPhotoGrouper.Group(photos);

        Assert.Equal(DiaryPhotoGrouper.MaxVisibleTiles, grouping.Groups.Count);
        Assert.Equal(6, grouping.HiddenTileCount);
        Assert.Equal(12, grouping.HiddenPhotoCount);
        Assert.True(grouping.HasMore);
        Assert.Equal(Today, grouping.Groups[^1].Day);
    }

    [Fact]
    public void TileWithMoreThanNinePhotos_CountsTheRest()
    {
        var grouping = DiaryPhotoGrouper.Group(Enumerable.Range(0, 12).Select(i => new DiaryPhoto($"p{i}", Today.ToDateTime(new TimeOnly(8, i)))));

        var tile = Assert.Single(grouping.Groups);
        Assert.Equal(DiaryPhotoGrouper.MaxPhotosPerTile, tile.Photos.Count);
        Assert.Equal(3, tile.HiddenPhotoCount);
        Assert.Equal(3, grouping.HiddenPhotoCount);
    }

    [Fact]
    public async Task Call_CarriesItsNoteAndShowsTheNoteIndicator()
    {
        var call = AddCall(10, "0664 1", null);
        _pool.Add(new DataPoolEntry
        {
            Kind = DataPoolSourceKind.Event,
            SourceEntityId = Guid.NewGuid(),
            TimestampUtc = At(10, 20),
            LocalTime = At(10, 20),
            Title = "Weihnachten besprochen",
            EventSource = EventSource.CallLog,
            RelatedCallId = call
        });

        await _timeline.LoadCommand.ExecuteAsync(null);

        var entry = Assert.Single(_timeline.Entries);
        Assert.True(entry.IsCall);
        Assert.True(entry.ShowsNoteIndicator);
        Assert.Equal("Weihnachten besprochen", entry.Details.Note);
    }

    [Fact]
    public async Task Trip_NamesStartAndDestinationWithoutClutter()
    {
        _pool.Add(new DataPoolEntry { Kind = DataPoolSourceKind.Place, SourceEntityId = Guid.NewGuid(), TimestampUtc = At(7), LocalTime = At(7), Title = "Zuhause", Duration = TimeSpan.FromHours(3) });
        AddTrip(10, "Billa");

        await _timeline.LoadCommand.ExecuteAsync(null);

        var trip = _timeline.Entries.Single(e => e.IsTrip);
        Assert.Equal("Von Zuhause nach Billa", trip.Summary);
        Assert.Contains(trip.Details.Lines, l => l.Label == AppResources.DiaryDetailStart && l.Value == "Zuhause");
        Assert.Contains(trip.Details.Lines, l => l.Label == AppResources.DiaryDetailDestination && l.Value == "Billa");
    }

    [Fact]
    public async Task Accordion_ExpandsAndCollapsesOnTap()
    {
        AddCall(10, "0664 1", null);
        await _timeline.LoadCommand.ExecuteAsync(null);
        var entry = Assert.Single(_timeline.Entries);

        entry.ToggleCommand.Execute(null);
        Assert.True(entry.IsExpanded);
        entry.ToggleCommand.Execute(null);
        Assert.False(entry.IsExpanded);
    }

    [Fact]
    public void Accordion_EntryWithoutDetails_StaysCollapsed()
    {
        var entry = new DiaryEntryViewModel(string.Empty, "x", "Text", string.Empty, "Text");

        entry.ToggleCommand.Execute(null);

        Assert.False(entry.CanExpand);
        Assert.False(entry.IsExpanded);
    }

    [Fact]
    public async Task CallBack_WithNumber_CallsIt()
    {
        AddCall(10, "0664 1", null);
        await _timeline.LoadCommand.ExecuteAsync(null);
        var entry = Assert.Single(_timeline.Entries);

        Assert.True(entry.CanCallBack);
        await entry.CallBackCommand.ExecuteAsync(null);

        Assert.Equal(["0664 1"], _phone.Called);
        Assert.False(_timeline.HasError);
    }

    [Fact]
    public async Task CallBack_WithoutNumber_UsesTheLinkedContact()
    {
        AddCall(10, null, Contact.Id);
        await _timeline.LoadCommand.ExecuteAsync(null);

        await Assert.Single(_timeline.Entries).CallBackCommand.ExecuteAsync(null);

        Assert.Equal(["0664 555"], _phone.Called);
    }

    [Fact]
    public async Task CallBack_WithoutAnyNumber_IsNotOffered()
    {
        AddCall(10, null, null);
        await _timeline.LoadCommand.ExecuteAsync(null);
        var entry = Assert.Single(_timeline.Entries);

        Assert.False(entry.CanCallBack);
        await entry.CallBackCommand.ExecuteAsync(null);
        Assert.Empty(_phone.Called);
    }

    [Fact]
    public async Task CallBack_WhenTheCallCannotStart_ShowsACalmError()
    {
        _phone.Result = false;
        AddCall(10, "0664 1", null);
        await _timeline.LoadCommand.ExecuteAsync(null);

        await Assert.Single(_timeline.Entries).CallBackCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.DiaryCallBackFailed, _timeline.ErrorMessage);
    }

    [Fact]
    public async Task CallBack_ContactWithoutNumber_ShowsTheNoNumberHint()
    {
        var timeline = new DiaryTimelineViewModel(
            _pool, _time, NullLogger<DiaryTimelineViewModel>.Instance, _photos, _thumbnails, _phone, new DashboardViewModelTests.StubContactService([Contact], null));
        AddCall(10, null, Contact.Id);
        await timeline.LoadCommand.ExecuteAsync(null);

        await Assert.Single(timeline.Entries).CallBackCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.DiaryCallBackNoNumber, timeline.ErrorMessage);
        Assert.Empty(_phone.Called);
    }

    [Fact]
    public async Task PhotoTakenDuringATrip_BecomesItsPreview_TheRestFormsATile()
    {
        AddTrip(10, "Billa");
        _photos.Photos.AddRange([new DiaryPhoto("trip.jpg", At(10, 10)), new DiaryPhoto("later.jpg", At(16))]);

        await _timeline.LoadCommand.ExecuteAsync(null);

        var trip = _timeline.Entries.Single(e => e.IsTrip);
        Assert.Equal("trip.jpg", Assert.Single(trip.Details.Photo!.Photos).Source);
        var tile = _timeline.Entries.Single(e => e.IsPhotoTile);
        Assert.Equal("later.jpg", Assert.Single(tile.PhotoTile!.Photos).Source);
    }

    [Fact]
    public async Task PhotosFilter_ShowsTheWeekAndLoadsThumbnailsButNoOriginals()
    {
        _photos.Photos.AddRange(Photos(Today.AddDays(-2), 9));
        _photos.Photos.AddRange(Photos(Today, 9, 10));
        _thumbnails.Generated["2026-12-11-9"] = "/cache/a.jpg";

        _timeline.SelectFilter(DiaryFilter.Photos);
        await _timeline.LoadCommand.ExecuteAsync(null);
        await _timeline.PendingThumbnails;

        Assert.Equal((Today.AddDays(1 - DiaryTimelineViewModel.PhotoPeriodDays), Today), _photos.LastRange);
        Assert.Equal(2, _timeline.Entries.Count);
        var photos = _timeline.Entries.SelectMany(e => e.PhotoTile!.Photos).ToList();
        Assert.Equal("/cache/a.jpg", photos.Single(p => p.Source == "2026-12-11-9").DisplaySource);
        Assert.False(_timeline.Viewer.IsOpen);
        Assert.Empty(_timeline.Viewer.Photos);
    }

    [Fact]
    public async Task TappingAPhoto_OpensTheFullscreenViewOnIt_AndClosingReleasesIt()
    {
        _photos.Photos.AddRange(Photos(Today, 9, 10));
        await _timeline.LoadCommand.ExecuteAsync(null);
        var tile = Assert.Single(_timeline.Entries).PhotoTile!;

        tile.Photos[1].OpenCommand.Execute(null);

        Assert.True(_timeline.Viewer.IsOpen);
        Assert.Equal(1, _timeline.Viewer.Position);
        _timeline.Viewer.CloseCommand.Execute(null);
        Assert.False(_timeline.Viewer.IsOpen);
        Assert.Empty(_timeline.Viewer.Photos);
    }

    [Fact]
    public void DiaryRoute_WithFilterQuery_PreselectsTheFilter()
    {
        var diary = CreateDiary();

        diary.ApplyQuery(new Dictionary<string, object> { [DiaryFilters.QueryKey] = "calls" });

        Assert.Equal(DiaryFilter.Calls, diary.Timeline.Filter);
        Assert.True(diary.Timeline.IsCallsFilter);
    }

    [Fact]
    public void CallLog_IsNoLongerATabRouteOrInvitationTarget()
    {
        var shell = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Shell", "AppShell.xaml")).Descendants().ToList();

        Assert.DoesNotContain(shell, e => e.Attributes().Any(a => a.Value.Contains("CallLog", StringComparison.Ordinal)));
        Assert.Null(typeof(Routes).GetField("CallLog"));
        Assert.Equal(DiaryFilters.CreateLocation(DiaryFilter.Calls), EngagementTexts.CreateInvitation(EngagementActivity.CallSomeone, new EngagementSnapshot(GamesAvailable: true, HasOpenGame: false, OpenListTitle: null)).Route);
        Assert.DoesNotContain("CallLogPage", File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MauiProgram.cs")), StringComparison.Ordinal);
    }

    [Fact]
    public void DiaryPage_ChipsScrollSidewaysInOneRow()
    {
        var page = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/DiaryPage.xaml")).Descendants().ToList();

        var row = Assert.Single(page, e => e.Name.LocalName == "ScrollView" && (string?)e.Attribute("Orientation") == "Horizontal");
        Assert.Equal("Never", (string?)row.Attribute("HorizontalScrollBarVisibility"));
        var stack = Assert.Single(row.Elements(), e => e.Name.LocalName == "HorizontalStackLayout");
        Assert.Equal("{Binding Timeline.FilterChips}", (string?)stack.Attribute("BindableLayout.ItemsSource"));
        Assert.Contains(page, e => (string?)e.Attribute("Command") == "{Binding CallBackCommand}" && (string?)e.Attribute("IsVisible") == "{Binding CanCallBack}");
    }

    [Fact]
    public void PhotoTiles_AreFrameless()
    {
        var styles = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")).Descendants().ToList();
        var tile = Assert.Single(styles, e => (string?)e.Attribute(XName.Get("Key", "http://schemas.microsoft.com/winfx/2009/xaml")) == "DiaryPhotoTileBorder");
        var setters = tile.Elements().ToDictionary(s => (string)s.Attribute("Property")!, s => (string)s.Attribute("Value")!);

        Assert.Equal("0", setters["StrokeThickness"]);
        Assert.Equal("0", setters["Padding"]);
    }

    private static IEnumerable<DiaryPhoto> Photos(DateOnly day, params int[] hours) =>
        hours.Select(h => new DiaryPhoto($"{day:yyyy-MM-dd}-{h}", day.ToDateTime(new TimeOnly(h, 0))));

    private static DateTime At(int hour, int minute = 0) => Today.ToDateTime(new TimeOnly(hour, minute));

    private Guid AddCall(int hour, string? number, Guid? contactId)
    {
        var id = Guid.NewGuid();
        _pool.Add(new DataPoolEntry
        {
            Kind = DataPoolSourceKind.Call,
            SourceEntityId = id,
            TimestampUtc = At(hour),
            LocalTime = At(hour),
            Title = "Tochter",
            Duration = TimeSpan.FromMinutes(12),
            CallDirection = CallDirection.Outgoing,
            PhoneNumber = number,
            RelatedContactId = contactId,
            RelatedCallId = id
        });
        return id;
    }

    private void AddTrip(int hour, string destination) => _pool.Add(new DataPoolEntry
    {
        Kind = DataPoolSourceKind.Place,
        SourceEntityId = Guid.NewGuid(),
        TimestampUtc = At(hour),
        LocalTime = At(hour),
        Title = destination,
        Duration = TimeSpan.FromMinutes(20),
        IsVehicleTrip = true
    });

    private DiaryViewModel CreateDiary()
    {
        var feed = new CardFeedViewModel(
            new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), _time, NullLogger<CardService>.Instance),
            new FakeCardAlertCoordinator(), _phone, new FakeNavigation(), new FakeDialogService(), new InlineUiDispatcher(), _time, NullLogger<CardFeedViewModel>.Instance);
        return new DiaryViewModel(_timeline, feed, new NoOpWorker(), new FakeNavigation(), NullLogger<DiaryViewModel>.Instance);
    }

    private sealed class NoOpWorker : IProactiveWorkerService
    {
        public Task<ProactiveRunResult> RunAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class FakeDiaryPhotos : IDiaryPhotoReader
    {
        public List<DiaryPhoto> Photos { get; } = new();

        public (DateOnly First, DateOnly Last) LastRange { get; private set; }

        public Task<IReadOnlyList<DiaryPhoto>> GetPhotosAsync(DateOnly firstDay, DateOnly lastDay, CancellationToken cancellationToken = default)
        {
            LastRange = (firstDay, lastDay);
            return Task.FromResult<IReadOnlyList<DiaryPhoto>>(Photos.Where(p => p.Day >= firstDay && p.Day <= lastDay).OrderBy(p => p.LocalTime).ToList());
        }
    }

    private sealed class FakeThumbnails : IPhotoThumbnailService
    {
        public Dictionary<string, string> Generated { get; } = new();

        public Task<IReadOnlyDictionary<string, string>> GetCachedAsync(IReadOnlyCollection<string> sources, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>());

        public Task<IReadOnlyDictionary<string, string>> EnsureAsync(IReadOnlyCollection<string> sources, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<string, string>>(Generated.Where(p => sources.Contains(p.Key)).ToDictionary());
    }
}

/// <summary>Guards the SQLite cache of the photo previews (issue #55).</summary>
public sealed class PhotoThumbnailServiceTests : IAsyncDisposable
{
    private readonly TestDatabase _db = new();
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"erinnerfant-thumbs-{Guid.NewGuid():N}");
    private readonly FakeGenerator _generator = new();
    private readonly PhotoThumbnailService _service;

    public PhotoThumbnailServiceTests()
    {
        _service = new PhotoThumbnailService(
            new PhotoThumbnailRepository(_db.Provider), _generator, new ThumbnailOptions(_folder), TimeProvider.System, NullLogger<PhotoThumbnailService>.Instance);
    }

    [Fact]
    public async Task Ensure_GeneratesOnceAndRemembersThePathInSqlite()
    {
        var first = await _service.EnsureAsync(["content://media/1", "content://media/2"]);
        var second = await _service.EnsureAsync(["content://media/1", "content://media/2"]);

        Assert.Equal(2, first.Count);
        Assert.Equal(first, second);
        Assert.Equal(2, _generator.Calls);
        var stored = await new PhotoThumbnailRepository(_db.Provider).GetAsync(["content://media/1"]);
        Assert.Equal(first["content://media/1"], stored["content://media/1"].ThumbnailPath);
    }

    [Fact]
    public async Task Cached_SkipsMissingFilesAndUnknownSources()
    {
        await _service.EnsureAsync(["a"]);
        File.Delete(Path.Combine(_folder, PhotoThumbnailService.GetFileName("a")));

        Assert.Empty(await _service.GetCachedAsync(["a", "b"]));
    }

    [Fact]
    public async Task Ensure_UnreadablePhoto_HasNoPreview()
    {
        _generator.Fail = true;

        Assert.Empty(await _service.EnsureAsync(["broken"]));
    }

    [Fact]
    public void FileName_IsStablePerSource()
    {
        Assert.Equal(PhotoThumbnailService.GetFileName("x"), PhotoThumbnailService.GetFileName("x"));
        Assert.NotEqual(PhotoThumbnailService.GetFileName("x"), PhotoThumbnailService.GetFileName("y"));
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    private sealed class FakeGenerator : IThumbnailGenerator
    {
        public int Calls { get; private set; }

        public bool Fail { get; set; }

        public bool IsSupported => true;

        public async Task<bool> TryCreateAsync(string source, string targetPath, int maxSide, CancellationToken cancellationToken = default)
        {
            Calls++;
            if (Fail)
            {
                return false;
            }

            await File.WriteAllTextAsync(targetPath, source, cancellationToken);
            return true;
        }
    }
}

/// <summary>Guards the timestamped contact cache of the start page (issue #55).</summary>
public sealed class ContactCacheServiceTests : IAsyncDisposable
{
    private readonly TestDatabase _db = new();
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 15, 0, 0, TimeSpan.Zero));
    private readonly ContactCacheService _cache;

    public ContactCacheServiceTests()
    {
        _cache = new ContactCacheService(_db.Contacts, _time, NullLogger<ContactCacheService>.Instance);
    }

    [Fact]
    public async Task Get_LoadsOnceWithATimestamp_AndIsFreshForAShortWhile()
    {
        await AddAsync("Anna");

        var snapshot = await _cache.GetAsync();

        Assert.Equal("Anna", Assert.Single(snapshot.Contacts).DisplayName);
        Assert.Equal(_time.GetUtcNow(), snapshot.LoadedAtUtc);
        Assert.True(_cache.IsFresh);
        _time.Advance(ContactCacheService.MinRefreshInterval);
        Assert.False(_cache.IsFresh);
        Assert.Same(snapshot, _cache.Current);
    }

    [Fact]
    public async Task Refresh_ReportsOnlyRealChanges()
    {
        await AddAsync("Anna");
        await _cache.GetAsync();

        Assert.False((await _cache.RefreshAsync()).Changed);
        await AddAsync("Bert");
        Assert.True((await _cache.RefreshAsync()).Changed);
    }

    [Fact]
    public async Task ContactServiceChanges_InvalidateTheCache()
    {
        var contact = await AddAsync("Anna");
        var service = new ContactService(_db.Contacts, _cache, _time, NullLogger<ContactService>.Instance);
        await _cache.GetAsync();

        await service.SetImportanceAsync(contact.Id, ContactImportance.Heart);

        Assert.Null(_cache.Current);
        Assert.Equal(ContactImportance.Heart, Assert.Single((await _cache.GetAsync()).Contacts).Importance);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    private async Task<SocialContact> AddAsync(string name)
    {
        var contact = new SocialContact { Id = Guid.NewGuid(), DeviceContactId = name, DisplayName = name };
        await _db.Contacts.SaveContactAsync(contact);
        return contact;
    }
}
