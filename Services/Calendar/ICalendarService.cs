using Erinnerfant.Models;

namespace Erinnerfant.Services.Calendar;

/// <summary>
/// Provides read access to calendar appointments: upcoming ones and those of any period, e.g. a past day of the diary.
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

    /// <summary>
    /// Gets the appointments in the range [<paramref name="from"/>, <paramref name="to"/>) from the app and,
    /// if enabled and accessible, the device calendar.
    /// </summary>
    /// <param name="from">Start of the time range, inclusive.</param>
    /// <param name="to">End of the time range, exclusive.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The appointments ordered by start time.</returns>
    Task<IReadOnlyList<Appointment>> GetAppointmentsAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default);
}
