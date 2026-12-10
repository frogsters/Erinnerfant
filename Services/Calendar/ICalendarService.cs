using Erinnerfant.Models;

namespace Erinnerfant.Services.Calendar;

/// <summary>
/// Provides read access to upcoming calendar appointments.
/// </summary>
public interface ICalendarService
{
    /// <summary>
    /// Gets the appointments within the given number of days, starting at <paramref name="from"/>.
    /// </summary>
    /// <param name="from">Start of the time range.</param>
    /// <param name="days">Number of days to include.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The appointments ordered by start time.</returns>
    Task<IReadOnlyList<Appointment>> GetUpcomingAppointmentsAsync(
        DateTime from,
        int days,
        CancellationToken cancellationToken = default);
}
