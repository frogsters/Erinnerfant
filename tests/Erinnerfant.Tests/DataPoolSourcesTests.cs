using Erinnerfant.Models;
using Erinnerfant.Services.Calendar;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>The real data pool sources on a SQLite database, in the user's time zone UTC+1.</summary>
public sealed class DataPoolSourcesTests : IAsyncLifetime
{
    private static readonly DateOnly Day = new(2026, 12, 11);
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("UTC+1", TimeSpan.FromHours(1), "UTC+1", "UTC+1");

    private readonly TestDatabase _db = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 20, 0, 0, TimeSpan.Zero), Zone);
    private readonly FeatureFlagService _features;
    private readonly StubCalendarService _calendar = new();
    private readonly FakeSettingsService _settings = new();

    public DataPoolSourcesTests()
    {
        _features = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
    }

    public Task InitializeAsync() => _features.InitializeAsync();

    public async Task DisposeAsync()
    {
        _features.Dispose();
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task Events_UseTheirLogTimeAndOlderEventsTheirDayWithoutTime()
    {
        var timed = NewEvent("Kuchen gebacken", Day, new DateTime(2026, 12, 11, 9, 15, 0, DateTimeKind.Utc));
        var legacy = NewEvent("Altes Ereignis", Day, loggedAtUtc: null);
        var otherDay = NewEvent("Gestern", Day.AddDays(-1), loggedAtUtc: null);
        foreach (var evt in new[] { timed, legacy, otherDay })
        {
            await _db.Database.SaveEventAsync(evt);
        }

        var entries = await new EventDataPoolSource(_db.Database, _time).GetEntriesAsync(DataPoolRange.ForDay(Day));

        Assert.Equal(2, entries.Count);
        var kuchen = entries.Single(e => e.SourceEntityId == timed.Id);
        Assert.Equal(new DateTime(2026, 12, 11, 10, 15, 0), kuchen.LocalTime);
        Assert.True(kuchen.HasTimeOfDay);
        Assert.Equal(EventSource.Manual, kuchen.EventSource);
        var old = entries.Single(e => e.SourceEntityId == legacy.Id);
        Assert.False(old.HasTimeOfDay);
        Assert.Equal(Day.ToDateTime(TimeOnly.MinValue), old.LocalTime);
        Assert.Equal(new DateTime(2026, 12, 10, 23, 0, 0), old.TimestampUtc);
    }

    [Fact]
    public async Task Events_LinkCallNotesToTheirCall()
    {
        var callId = Guid.NewGuid();
        var note = NewEvent("Telefonat mit Mama: Essen", Day, new DateTime(2026, 12, 11, 16, 0, 0, DateTimeKind.Utc));
        note.Source = EventSource.CallLog;
        note.SourceReferenceId = callId;
        var list = NewEvent("Einkauf: Milch erledigt", Day, new DateTime(2026, 12, 11, 8, 0, 0, DateTimeKind.Utc));
        list.Source = EventSource.List;
        list.SourceReferenceId = Guid.NewGuid();
        await _db.Database.SaveEventAsync(note);
        await _db.Database.SaveEventAsync(list);

        var entries = await new EventDataPoolSource(_db.Database, _time).GetEntriesAsync(DataPoolRange.ForDay(Day));

        Assert.Equal(callId, entries.Single(e => e.SourceEntityId == note.Id).RelatedCallId);
        Assert.Null(entries.Single(e => e.SourceEntityId == list.Id).RelatedCallId);
    }

    [Fact]
    public async Task Appointments_AreReadForTheLocalDaysWithTheirLocation()
    {
        _calendar.Appointments.Add(new Appointment { Id = Guid.NewGuid(), Title = "Arzt", Location = " Ordination ", DateTime = Day.ToDateTime(new TimeOnly(14, 30)) });
        _calendar.Appointments.Add(new Appointment { Id = Guid.NewGuid(), Title = "Friseur", Location = " ", DateTime = Day.ToDateTime(new TimeOnly(9, 0)) });

        var source = new AppointmentDataPoolSource(_calendar, _time);
        var entries = await source.GetEntriesAsync(DataPoolRange.ForDay(Day));

        Assert.Equal(FeatureNames.Appointments, source.RequiredFeature);
        Assert.Equal((Day.ToDateTime(TimeOnly.MinValue), Day.AddDays(1).ToDateTime(TimeOnly.MinValue)), _calendar.LastRange);
        var arzt = entries.Single(e => e.Title == "Arzt");
        Assert.Equal("Ordination", arzt.Detail);
        Assert.Equal(new DateTime(2026, 12, 11, 13, 30, 0), arzt.TimestampUtc);
        Assert.Null(entries.Single(e => e.Title == "Friseur").Detail);
    }

    [Fact]
    public async Task Places_ShowVisitsOfKnownPlacesAndVehicleTripsButNoUnknownOrDeletedPlaces()
    {
        var billa = await AddPlaceAsync("Billa", PlaceSource.AutoDetected, PlaceStatus.Suggested, PlaceIcon.Shop);
        var car = await AddPlaceAsync("Auto", PlaceSource.Vehicle, PlaceStatus.Active, PlaceIcon.Car);
        var deleted = await AddPlaceAsync("Gelöscht", PlaceSource.AutoDetected, PlaceStatus.Dismissed, PlaceIcon.None);
        var arrived = new DateTime(2026, 12, 11, 8, 0, 0, DateTimeKind.Utc);
        await AddVisitAsync(billa.Id, arrived, TimeSpan.FromMinutes(25));
        await AddVisitAsync(car.Id, arrived.AddHours(-1), TimeSpan.FromMinutes(12));
        await AddVisitAsync(deleted.Id, arrived.AddHours(2), TimeSpan.FromMinutes(30));
        await AddVisitAsync(placeId: null, arrived.AddHours(3), TimeSpan.FromMinutes(30));
        await AddVisitAsync(billa.Id, arrived.AddDays(1), TimeSpan.FromMinutes(30));

        var entries = await new PlaceDataPoolSource(_db.Places, _db.History, _settings, _time).GetEntriesAsync(DataPoolRange.ForDay(Day));

        Assert.Equal(2, entries.Count);
        var stay = entries.Single(e => e.Title == "Billa");
        Assert.Equal(new DateTime(2026, 12, 11, 9, 0, 0), stay.LocalTime);
        Assert.Equal(TimeSpan.FromMinutes(25), stay.Duration);
        Assert.Equal(billa.Id, stay.RelatedPlaceId);
        Assert.Equal(PlaceIcon.Shop, stay.PlaceIcon);
        Assert.False(stay.IsVehicleTrip);
        Assert.True(entries.Single(e => e.Title == "Auto").IsVehicleTrip);
    }

    [Fact]
    public async Task Places_WithoutVisits_DoNotLoadThePlaces()
    {
        var entries = await new PlaceDataPoolSource(_db.Places, _db.History, _settings, _time).GetEntriesAsync(DataPoolRange.ForDay(Day));

        Assert.Empty(entries);
    }

    [Fact]
    public async Task Calls_AreNamedAfterThePersonThenTheContactThenTheCallLog()
    {
        var anna = new Person { Id = Guid.NewGuid(), Name = "Anna (Tochter)" };
        await _db.People.SavePersonAsync(anna);
        var mama = await AddContactAsync("Mama", "+43 664 1234567");
        var start = new DateTime(2026, 12, 11, 16, 5, 0, DateTimeKind.Utc);
        var withPerson = await AddCallAsync("0699 7777777", "Anna", start, personId: anna.Id);
        var withContact = await AddCallAsync("0664/1234567", "M.", start.AddHours(1), durationSeconds: 300);
        var unknown = await AddCallAsync(null, null, start.AddHours(2), direction: CallDirection.Missed);
        await AddCallAsync("0664 1234567", "Mama", start.AddDays(1));

        var entries = await CallSource().GetEntriesAsync(DataPoolRange.ForDay(Day));

        Assert.Equal(3, entries.Count);
        Assert.Equal("Anna (Tochter)", entries.Single(e => e.SourceEntityId == withPerson.Id).Title);
        var contactCall = entries.Single(e => e.SourceEntityId == withContact.Id);
        Assert.Equal("Mama", contactCall.Title);
        Assert.Equal(mama.Id, contactCall.RelatedContactId);
        Assert.Equal(TimeSpan.FromMinutes(5), contactCall.Duration);
        Assert.Equal(new DateTime(2026, 12, 11, 18, 5, 0), contactCall.LocalTime);
        Assert.Equal(CallDirection.Incoming, contactCall.CallDirection);
        var missed = entries.Single(e => e.SourceEntityId == unknown.Id);
        Assert.Equal(CallDirection.Missed, missed.CallDirection);
        Assert.Null(missed.Duration);
        Assert.False(string.IsNullOrWhiteSpace(missed.Title));
    }

    [Fact]
    public async Task Calls_WithContactGroupsDisabled_UseTheCallLogName()
    {
        await AddContactAsync("Mama", "+43 664 1234567");
        await _features.SetFeatureEnabledAsync(FeatureNames.Contacts, false);
        await AddCallAsync("0664 1234567", "Mutti", new DateTime(2026, 12, 11, 16, 5, 0, DateTimeKind.Utc));

        var entry = Assert.Single(await CallSource().GetEntriesAsync(DataPoolRange.ForDay(Day)));

        Assert.Equal("Mutti", entry.Title);
        Assert.Null(entry.RelatedContactId);
    }

    [Fact]
    public async Task AllSources_ThroughThePool_FormOneChronologicalDayWithCallNotesOnTheirCalls()
    {
        await AddContactAsync("Mama", "+43 664 1234567");
        var place = await AddPlaceAsync("Zuhause", PlaceSource.Manual, PlaceStatus.Active, PlaceIcon.Home);
        await AddVisitAsync(place.Id, new DateTime(2026, 12, 11, 6, 0, 0, DateTimeKind.Utc), TimeSpan.FromHours(2));
        _calendar.Appointments.Add(new Appointment { Id = Guid.NewGuid(), Title = "Arzt", DateTime = Day.ToDateTime(new TimeOnly(14, 30)) });
        var call = await AddCallAsync("0664 1234567", null, new DateTime(2026, 12, 11, 16, 5, 0, DateTimeKind.Utc));
        var note = NewEvent("Telefonat mit Mama: Essen am Sonntag", Day, call.TimestampUtc);
        note.Source = EventSource.CallLog;
        note.SourceReferenceId = call.Id;
        await _db.Database.SaveEventAsync(note);
        await _db.Database.SaveEventAsync(NewEvent("Kuchen gebacken", Day, new DateTime(2026, 12, 11, 10, 0, 0, DateTimeKind.Utc)));

        var pool = new DataPoolService(
            [new EventDataPoolSource(_db.Database, _time), new AppointmentDataPoolSource(_calendar, _time), new PlaceDataPoolSource(_db.Places, _db.History, _settings, _time), CallSource()],
            _db.Contacts,
            _features,
            NullLogger<DataPoolService>.Instance);
        var result = await pool.GetDayAsync(Day);

        Assert.True(result.IsComplete);
        Assert.Equal(new[] { "Zuhause", "Kuchen gebacken", "Arzt", "Mama" }, result.Entries.Select(e => e.Title));
        Assert.Equal("Telefonat mit Mama: Essen am Sonntag", result.Entries[^1].Detail);
    }

    [Fact]
    public async Task VehicleTrips_BelowTheThresholds_StayLoggedButAreImplausible()
    {
        var car = await AddPlaceAsync("Auto", PlaceSource.Vehicle, PlaceStatus.Active, PlaceIcon.Car);
        var start = new DateTime(2026, 12, 11, 8, 0, 0, DateTimeKind.Utc);
        var valid = await AddTripVisitAsync(car.Id, start, TimeSpan.FromMinutes(5), distanceMeters: 2000);
        var tooShort = await AddTripVisitAsync(car.Id, start.AddHours(1), TimeSpan.FromMinutes(4.9), distanceMeters: 5000);
        var tooNear = await AddTripVisitAsync(car.Id, start.AddHours(2), TimeSpan.FromMinutes(20), distanceMeters: 1999);
        var unknownDistance = await AddTripVisitAsync(car.Id, start.AddHours(3), TimeSpan.FromMinutes(20), distanceMeters: null);

        var entries = await new PlaceDataPoolSource(_db.Places, _db.History, _settings, _time).GetEntriesAsync(DataPoolRange.ForDay(Day));

        Assert.Equal(4, entries.Count);
        var plausible = entries.Single(e => e.SourceEntityId == valid);
        Assert.True(plausible.IsScorable);
        Assert.Equal(2000, plausible.DistanceMeters);
        Assert.All(entries.Where(e => e.SourceEntityId != valid), e => Assert.True(e.IsImplausible));
        Assert.False(entries.Single(e => e.SourceEntityId == tooShort).IsScorable);
        Assert.False(entries.Single(e => e.SourceEntityId == tooNear).IsScorable);
        Assert.False(entries.Single(e => e.SourceEntityId == unknownDistance).IsScorable);
    }

    [Fact]
    public async Task VehicleTrips_FollowTheThresholdsOfTheSettings()
    {
        var car = await AddPlaceAsync("Auto", PlaceSource.Vehicle, PlaceStatus.Active, PlaceIcon.Car);
        var trip = await AddTripVisitAsync(car.Id, new DateTime(2026, 12, 11, 8, 0, 0, DateTimeKind.Utc), TimeSpan.FromMinutes(3), distanceMeters: 1200);
        _settings.Save(_settings.Current with { MinimumTripMinutes = 2, MinimumTripMeters = 1000 });

        var entry = Assert.Single(await new PlaceDataPoolSource(_db.Places, _db.History, _settings, _time).GetEntriesAsync(DataPoolRange.ForDay(Day)));

        Assert.Equal(trip, entry.SourceEntityId);
        Assert.True(entry.IsScorable);
    }

    [Fact]
    public async Task Stays_AreNeverImplausibleButCanBeExcluded()
    {
        var billa = await AddPlaceAsync("Billa", PlaceSource.AutoDetected, PlaceStatus.Active, PlaceIcon.Shop);
        await AddVisitAsync(billa.Id, new DateTime(2026, 12, 11, 8, 0, 0, DateTimeKind.Utc), TimeSpan.FromMinutes(1));
        var source = new PlaceDataPoolSource(_db.Places, _db.History, _settings, _time);
        var stay = Assert.Single(await source.GetEntriesAsync(DataPoolRange.ForDay(Day)));
        Assert.True(stay.IsScorable);

        await _db.ScoringExclusions.SetExcludedAsync(ScoredRecordKind.PlaceVisit, stay.SourceEntityId, isExcluded: true);

        var excluded = Assert.Single(await source.GetEntriesAsync(DataPoolRange.ForDay(Day)));
        Assert.False(excluded.IsImplausible);
        Assert.True(excluded.IsExcludedFromScoring);
        Assert.False(excluded.IsScorable);
    }

    private async Task<Guid> AddTripVisitAsync(Guid vehicleId, DateTime startUtc, TimeSpan duration, double? distanceMeters)
    {
        var trip = new DriveTrip { Id = Guid.NewGuid(), StartedAtUtc = startUtc, EndedAtUtc = startUtc + duration, VehiclePlaceId = vehicleId, DistanceMeters = distanceMeters };
        await _db.History.SaveTripAsync(trip);
        var visit = new PlaceVisit { Id = Guid.NewGuid(), PlaceId = vehicleId, DriveTripId = trip.Id, ArrivedAtUtc = startUtc, DepartedAtUtc = startUtc + duration };
        await _db.Places.SaveVisitAsync(visit, cluster: null, place: null);
        return visit.Id;
    }

    private CallDataPoolSource CallSource() =>
        new(_db.Calls, _db.People, _db.Contacts, _features, _time, new FakeSettingsService(), NullLogger<CallDataPoolSource>.Instance);

    private static Event NewEvent(string title, DateOnly day, DateTime? loggedAtUtc) => new()
    {
        Id = Guid.NewGuid(),
        Date = day.ToDateTime(TimeOnly.MinValue),
        LoggedAtUtc = loggedAtUtc,
        Title = title,
        Source = EventSource.Manual
    };

    private async Task<Place> AddPlaceAsync(string name, PlaceSource source, PlaceStatus status, PlaceIcon icon)
    {
        var place = new Place { Id = Guid.NewGuid(), Name = name, Source = source, Status = status, Icon = icon, Latitude = 48.2, Longitude = 16.37 };
        await _db.Places.SavePlaceAsync(place);
        return place;
    }

    private async Task AddVisitAsync(Guid? placeId, DateTime arrivedAtUtc, TimeSpan duration)
    {
        var visit = new PlaceVisit { Id = Guid.NewGuid(), PlaceId = placeId, ArrivedAtUtc = arrivedAtUtc, DepartedAtUtc = arrivedAtUtc + duration };
        await _db.Places.SaveVisitAsync(visit, cluster: null, place: null);
    }

    private async Task<SocialContact> AddContactAsync(string name, string number)
    {
        var contact = new SocialContact { Id = Guid.NewGuid(), DeviceContactId = Guid.NewGuid().ToString(), DisplayName = name };
        var phone = new ContactPhoneNumber { Id = Guid.NewGuid(), ContactId = contact.Id, Number = number, MatchKey = PhoneNumberMatcher.GetMatchKey(number)! };
        await _db.Contacts.ApplySyncAsync([new SocialContactDetails(contact, [phone])], []);
        return contact;
    }

    private async Task<CallRecord> AddCallAsync(
        string? number,
        string? contactName,
        DateTime timestampUtc,
        Guid? personId = null,
        int durationSeconds = 0,
        CallDirection direction = CallDirection.Incoming)
    {
        var call = new CallRecord
        {
            Id = Guid.NewGuid(),
            PhoneNumber = number,
            ContactName = contactName,
            TimestampUtc = timestampUtc,
            PersonId = personId,
            DurationSeconds = durationSeconds,
            Direction = direction
        };
        await _db.Calls.SaveAsync(call);
        return call;
    }

    private sealed class StubCalendarService : ICalendarService
    {
        public List<Appointment> Appointments { get; } = new();

        public (DateTime From, DateTime To)? LastRange { get; private set; }

        public Task<IReadOnlyList<Appointment>> GetUpcomingAppointmentsAsync(DateTime from, int days, CancellationToken cancellationToken = default) =>
            GetAppointmentsAsync(from, from.Date.AddDays(days), cancellationToken);

        public Task<IReadOnlyList<Appointment>> GetAppointmentsAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
        {
            LastRange = (from, to);
            return Task.FromResult<IReadOnlyList<Appointment>>(
                Appointments.Where(a => a.DateTime >= from && a.DateTime < to).OrderBy(a => a.DateTime).ToList());
        }
    }
}
