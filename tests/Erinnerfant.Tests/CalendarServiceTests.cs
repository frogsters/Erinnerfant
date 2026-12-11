using Erinnerfant.Models;
using Erinnerfant.Services.Calendar;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class CalendarServiceTests : IAsyncLifetime
{
    private static readonly DateTime Today = new(2026, 12, 11);

    private readonly TestDatabase _db = new();
    private readonly FakeDeviceCalendarSource _device = new();
    private readonly FeatureFlagService _features;
    private readonly CalendarService _service;

    public CalendarServiceTests()
    {
        _features = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
        _service = new CalendarService(_device, _db.Database, _features, NullLogger<CalendarService>.Instance);
    }

    public Task InitializeAsync() => _features.InitializeAsync();

    public async Task DisposeAsync()
    {
        _features.Dispose();
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task WithDeviceCalendarEnabled_ReturnsDeviceAppointments()
    {
        var appointments = await _service.GetUpcomingAppointmentsAsync(Today, 3);

        Assert.Equal("Arzt", Assert.Single(appointments).Title);
        Assert.Equal(1, _device.Calls);
    }

    [Fact]
    public async Task WithDeviceCalendarDisabled_DoesNotReadTheDeviceCalendar()
    {
        await _features.SetFeatureEnabledAsync(FeatureNames.DeviceCalendar, false);

        var appointments = await _service.GetUpcomingAppointmentsAsync(Today, 3);

        Assert.Empty(appointments);
        Assert.Equal(0, _device.Calls);
    }

    [Fact]
    public async Task GetAppointmentsAsync_MergesLocalAndDeviceAppointmentsOfThePeriodByTime()
    {
        var day = Today.AddDays(-3);
        var connection = await _db.Provider.GetConnectionAsync();
        await connection.InsertAsync(new Appointment { Id = Guid.NewGuid(), Title = "Friseur", DateTime = day.AddHours(8) });
        await connection.InsertAsync(new Appointment { Id = Guid.NewGuid(), Title = "Später", DateTime = day.AddDays(1).AddHours(8) });

        var appointments = await _service.GetAppointmentsAsync(day, day.AddDays(1));

        Assert.Equal(new[] { "Friseur", "Arzt" }, appointments.Select(a => a.Title));
        Assert.Equal((day, day.AddDays(1)), _device.LastRange);
    }

    [Fact]
    public async Task GetAppointmentsAsync_WhenTheDeviceCalendarFails_ReturnsTheLocalAppointments()
    {
        _device.Failure = new InvalidOperationException("Kalender kaputt");
        var connection = await _db.Provider.GetConnectionAsync();
        await connection.InsertAsync(new Appointment { Id = Guid.NewGuid(), Title = "Friseur", DateTime = Today.AddHours(8) });

        var appointments = await _service.GetAppointmentsAsync(Today, Today.AddDays(1));

        Assert.Equal("Friseur", Assert.Single(appointments).Title);
    }

    private sealed class FakeDeviceCalendarSource : IDeviceCalendarSource
    {
        public int Calls { get; private set; }

        public (DateTime From, DateTime To)? LastRange { get; private set; }

        public Exception? Failure { get; set; }

        public Task<IReadOnlyList<Appointment>?> GetAppointmentsAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
        {
            Calls++;
            LastRange = (from, to);
            if (Failure is not null)
            {
                return Task.FromException<IReadOnlyList<Appointment>?>(Failure);
            }

            IReadOnlyList<Appointment> result = new[] { new Appointment { Id = Guid.NewGuid(), Title = "Arzt", DateTime = from.AddHours(10) } };
            return Task.FromResult<IReadOnlyList<Appointment>?>(result);
        }
    }
}
