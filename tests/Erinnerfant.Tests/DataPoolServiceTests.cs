using Erinnerfant.Models;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class DataPoolServiceTests : IAsyncLifetime
{
    private static readonly DateOnly Day = new(2026, 12, 11);

    private readonly TestDatabase _db = new();
    private readonly FeatureFlagService _features;
    private readonly FakeDataPoolSource _events = new(DataPoolSourceKind.Event, requiredFeature: null);
    private readonly FakeDataPoolSource _appointments = new(DataPoolSourceKind.Appointment, FeatureNames.Appointments);
    private readonly FakeDataPoolSource _places = new(DataPoolSourceKind.Place, FeatureNames.Places);
    private readonly FakeDataPoolSource _calls = new(DataPoolSourceKind.Call, FeatureNames.CallLog);
    private readonly DataPoolService _service;

    public DataPoolServiceTests()
    {
        _features = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
        _service = new DataPoolService([_events, _appointments, _places, _calls], _db.Contacts, _features, NullLogger<DataPoolService>.Instance);
    }

    public Task InitializeAsync() => _features.InitializeAsync();

    public async Task DisposeAsync()
    {
        _features.Dispose();
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task GetDayAsync_CombinesAllSourcesInChronologicalOrder()
    {
        _calls.Entries.Add(Entry(DataPoolSourceKind.Call, "Mama", 17, 5));
        _events.Entries.Add(Entry(DataPoolSourceKind.Event, "Kuchen gebacken", 10, 15));
        _places.Entries.Add(Entry(DataPoolSourceKind.Place, "Billa", 9, 0));
        _appointments.Entries.Add(Entry(DataPoolSourceKind.Appointment, "Arzt", 14, 30));

        var result = await _service.GetDayAsync(Day);

        Assert.True(result.IsComplete);
        Assert.Equal(new[] { "Billa", "Kuchen gebacken", "Arzt", "Mama" }, result.Entries.Select(e => e.Title));
        Assert.All(new[] { _events, _appointments, _places, _calls }, s => Assert.Equal(DataPoolRange.ForDay(Day), s.LastRange));
    }

    [Fact]
    public async Task GetDayAsync_PutsEntriesWithoutTimeOfDayFirstAndOrdersTiesDeterministically()
    {
        _events.Entries.Add(Entry(DataPoolSourceKind.Event, "Später", 8, 0));
        _events.Entries.Add(Entry(DataPoolSourceKind.Event, "Ohne Uhrzeit", 0, 0) with { HasTimeOfDay = false });
        _calls.Entries.Add(Entry(DataPoolSourceKind.Call, "Anna", 0, 0));
        _events.Entries.Add(Entry(DataPoolSourceKind.Event, "B", 8, 0));

        var result = await _service.GetDayAsync(Day);

        Assert.Equal(new[] { "Ohne Uhrzeit", "Anna", "B", "Später" }, result.Entries.Select(e => e.Title));
    }

    [Fact]
    public async Task GetDayAsync_WhenOneSourceFails_ReturnsTheOthersAndReportsTheFailedSource()
    {
        _appointments.Failure = new InvalidOperationException("Kein Kalenderzugriff");
        _events.Entries.Add(Entry(DataPoolSourceKind.Event, "Spaziergang", 10, 0));
        _calls.Entries.Add(Entry(DataPoolSourceKind.Call, "Mama", 11, 0));

        var result = await _service.GetDayAsync(Day);

        Assert.False(result.IsComplete);
        Assert.Equal(new[] { DataPoolSourceKind.Appointment }, result.FailedSources);
        Assert.Equal(new[] { "Spaziergang", "Mama" }, result.Entries.Select(e => e.Title));
    }

    [Fact]
    public async Task GetDayAsync_WhenCancelled_Throws()
    {
        _events.Failure = new OperationCanceledException();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _service.GetDayAsync(Day));
    }

    [Fact]
    public async Task GetDayAsync_SkipsSourcesOfDisabledFeatures()
    {
        await _features.SetFeatureEnabledAsync(FeatureNames.Places, false);
        await _features.SetFeatureEnabledAsync(FeatureNames.CallLog, false);
        _places.Entries.Add(Entry(DataPoolSourceKind.Place, "Billa", 9, 0));
        _calls.Entries.Add(Entry(DataPoolSourceKind.Call, "Mama", 11, 0));
        _events.Entries.Add(Entry(DataPoolSourceKind.Event, "Spaziergang", 10, 0));

        var result = await _service.GetDayAsync(Day);

        Assert.True(result.IsComplete);
        Assert.Equal("Spaziergang", Assert.Single(result.Entries).Title);
        Assert.Equal(0, _places.ReadCount);
        Assert.Equal(0, _calls.ReadCount);
    }

    [Fact]
    public async Task GetDayAsync_ShowsACallNoteOnItsCallInsteadOfTwice()
    {
        var call = Entry(DataPoolSourceKind.Call, "Mama", 17, 5);
        _calls.Entries.Add(call);
        _events.Entries.Add(Entry(DataPoolSourceKind.Event, "Telefonat mit Mama: Sonntag Essen", 17, 10) with { RelatedCallId = call.SourceEntityId });
        _events.Entries.Add(Entry(DataPoolSourceKind.Event, "Telefonat mit Anna: Geburtstag", 18, 0) with { RelatedCallId = Guid.NewGuid() });

        var result = await _service.GetDayAsync(Day);

        Assert.Equal(2, result.Entries.Count);
        var merged = result.Entries[0];
        Assert.Equal(DataPoolSourceKind.Call, merged.Kind);
        Assert.Equal("Mama", merged.Title);
        Assert.Equal("Telefonat mit Mama: Sonntag Essen", merged.Detail);
        Assert.Equal(DataPoolSourceKind.Event, result.Entries[1].Kind);
    }

    [Fact]
    public async Task GetEntriesAsync_ReturnsTheDaysOfTheRangeOnly()
    {
        _events.Entries.Add(Entry(DataPoolSourceKind.Event, "Vorgestern", 10, 0, Day.AddDays(-2)));
        _events.Entries.Add(Entry(DataPoolSourceKind.Event, "Gestern", 10, 0, Day.AddDays(-1)));
        _events.Entries.Add(Entry(DataPoolSourceKind.Event, "Heute", 10, 0));
        _events.Entries.Add(Entry(DataPoolSourceKind.Event, "Morgen", 10, 0, Day.AddDays(1)));

        var range = new DataPoolRange(Day.AddDays(-1), Day);
        var result = await _service.GetEntriesAsync(range);

        Assert.Equal(new[] { "Gestern", "Heute" }, result.Entries.Select(e => e.Title));
        Assert.Equal(new[] { "Gestern" }, result.ForDay(Day.AddDays(-1)).Select(e => e.Title));
        Assert.Equal(range, _events.LastRange);
    }

    [Fact]
    public async Task GetEntriesAsync_WithSourceFilter_ReadsOnlyTheRequestedSources()
    {
        _events.Entries.Add(Entry(DataPoolSourceKind.Event, "Spaziergang", 10, 0));
        _calls.Entries.Add(Entry(DataPoolSourceKind.Call, "Mama", 11, 0));

        var result = await _service.GetEntriesAsync(DataPoolRange.ForDay(Day), [DataPoolSourceKind.Call]);

        Assert.Equal("Mama", Assert.Single(result.Entries).Title);
        Assert.Equal(0, _events.ReadCount);
    }

    [Fact]
    public async Task GetEntriesAsync_WithoutMatchingSources_ReturnsAnEmptyCompleteResult()
    {
        var result = await _service.GetEntriesAsync(DataPoolRange.ForDay(Day), [DataPoolSourceKind.Contact]);

        Assert.Empty(result.Entries);
        Assert.True(result.IsComplete);
    }

    [Fact]
    public async Task GetContactsAsync_ReturnsSummariesOfActiveAndInactiveContacts()
    {
        var lastCall = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        await _db.Contacts.SaveContactAsync(Contact("Mama", ContactGroup.Family, ContactImportance.Heart, isActive: true, lastCall));
        await _db.Contacts.SaveContactAsync(Contact("Alter Freund", ContactGroup.Friends, ContactImportance.Unmarked, isActive: false, null));

        var contacts = await _service.GetContactsAsync();

        Assert.Equal(new[] { "Alter Freund", "Mama" }, contacts.Select(c => c.DisplayName));
        var mama = contacts[1];
        Assert.Equal(ContactGroup.Family, mama.Group);
        Assert.Equal(ContactImportance.Heart, mama.Importance);
        Assert.True(mama.IsActive);
        Assert.Equal(lastCall, mama.LastCalledAtUtc);
        Assert.False(contacts[0].IsActive);
    }

    [Fact]
    public async Task GetContactsAsync_WithContactGroupsDisabled_ReturnsNothing()
    {
        await _db.Contacts.SaveContactAsync(Contact("Mama", ContactGroup.Family, ContactImportance.Heart, isActive: true, null));
        await _features.SetFeatureEnabledAsync(FeatureNames.Contacts, false);

        Assert.Empty(await _service.GetContactsAsync());
    }

    [Fact]
    public void Range_RejectsALastDayBeforeTheFirstDay()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DataPoolRange(Day, Day.AddDays(-1)));
    }

    [Fact]
    public void Range_CoversWholeLocalDaysInUtc()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("UTC+1", TimeSpan.FromHours(1), "UTC+1", "UTC+1");
        var range = new DataPoolRange(Day.AddDays(-1), Day);

        Assert.Equal(new DateTime(2026, 12, 9, 23, 0, 0), range.GetStartUtc(zone));
        Assert.Equal(new DateTime(2026, 12, 11, 23, 0, 0), range.GetEndUtc(zone));
        Assert.True(range.Contains(Day.AddDays(-1)));
        Assert.False(range.Contains(Day.AddDays(1)));
    }

    private static DataPoolEntry Entry(DataPoolSourceKind kind, string title, int hour, int minute, DateOnly? day = null)
    {
        var local = (day ?? Day).ToDateTime(new TimeOnly(hour, minute));
        return new DataPoolEntry
        {
            Kind = kind,
            SourceEntityId = Guid.NewGuid(),
            TimestampUtc = local,
            LocalTime = local,
            Title = title
        };
    }

    private static SocialContact Contact(string name, ContactGroup group, ContactImportance importance, bool isActive, DateTime? lastCalledAtUtc) => new()
    {
        Id = Guid.NewGuid(),
        DeviceContactId = Guid.NewGuid().ToString(),
        DisplayName = name,
        Group = group,
        Importance = importance,
        IsActive = isActive,
        LastCalledAtUtc = lastCalledAtUtc
    };

    private sealed class FakeDataPoolSource : IDataPoolSource
    {
        public FakeDataPoolSource(DataPoolSourceKind kind, string? requiredFeature)
        {
            Kind = kind;
            RequiredFeature = requiredFeature;
        }

        public DataPoolSourceKind Kind { get; }

        public string? RequiredFeature { get; }

        public List<DataPoolEntry> Entries { get; } = new();

        public Exception? Failure { get; set; }

        public int ReadCount { get; private set; }

        public DataPoolRange? LastRange { get; private set; }

        public Task<IReadOnlyList<DataPoolEntry>> GetEntriesAsync(DataPoolRange range, CancellationToken cancellationToken = default)
        {
            ReadCount++;
            LastRange = range;
            return Failure is null
                ? Task.FromResult<IReadOnlyList<DataPoolEntry>>(Entries.ToList())
                : Task.FromException<IReadOnlyList<DataPoolEntry>>(Failure);
        }
    }
}
