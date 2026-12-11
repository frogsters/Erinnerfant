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

    private sealed class FakeDeviceCalendarSource : IDeviceCalendarSource
    {
        public int Calls { get; private set; }

        public Task<IReadOnlyList<Appointment>?> GetAppointmentsAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
        {
            Calls++;
            IReadOnlyList<Appointment> result = new[] { new Appointment { Id = Guid.NewGuid(), Title = "Arzt", DateTime = from.AddHours(10) } };
            return Task.FromResult<IReadOnlyList<Appointment>?>(result);
        }
    }
}
