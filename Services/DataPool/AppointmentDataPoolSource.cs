using Erinnerfant.Models;
using Erinnerfant.Services.Calendar;
using Erinnerfant.Services.Features;

namespace Erinnerfant.Services.DataPool;

/// <summary>
/// Data pool source of the <see cref="Appointment"/>s of the app and the device calendar. The calendar
/// service already falls back to the app's appointments if the device calendar is unavailable.
/// </summary>
public sealed class AppointmentDataPoolSource : IDataPoolSource
{
    private readonly ICalendarService _calendar;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppointmentDataPoolSource"/> class.
    /// </summary>
    public AppointmentDataPoolSource(ICalendarService calendar, TimeProvider timeProvider)
    {
        _calendar = calendar;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public DataPoolSourceKind Kind => DataPoolSourceKind.Appointment;

    /// <inheritdoc />
    public string? RequiredFeature => FeatureNames.Appointments;

    /// <inheritdoc />
    public async Task<IReadOnlyList<DataPoolEntry>> GetEntriesAsync(DataPoolRange range, CancellationToken cancellationToken = default)
    {
        var zone = _timeProvider.LocalTimeZone;
        var appointments = await _calendar.GetAppointmentsAsync(range.StartLocal, range.EndLocal, cancellationToken);
        return appointments
            .Select(appointment =>
            {
                var local = DateTime.SpecifyKind(appointment.DateTime, DateTimeKind.Unspecified);
                return new DataPoolEntry
                {
                    Kind = DataPoolSourceKind.Appointment,
                    SourceEntityId = appointment.Id,
                    TimestampUtc = DataPoolTime.ToUtc(local, zone),
                    LocalTime = local,
                    Title = appointment.Title,
                    Detail = string.IsNullOrWhiteSpace(appointment.Location) ? null : appointment.Location.Trim()
                };
            })
            .ToList();
    }
}
