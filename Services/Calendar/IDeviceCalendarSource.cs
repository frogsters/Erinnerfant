using Erinnerfant.Models;

namespace Erinnerfant.Services.Calendar;

/// <summary>
/// Platform-specific read access to the device calendar.
/// </summary>
public interface IDeviceCalendarSource
{
    /// <summary>
    /// Reads appointments in the range [<paramref name="from"/>, <paramref name="to"/>), requesting
    /// permission if necessary.
    /// </summary>
    /// <returns>The appointments, or <c>null</c> if the calendar is unavailable or access was denied.</returns>
    Task<IReadOnlyList<Appointment>?> GetAppointmentsAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default);
}
