using Erinnerfant.Models;

namespace Erinnerfant.Services.Calendar;

/// <summary>
/// Fallback for platforms without a device calendar implementation yet (iOS/Mac Catalyst, see #6).
/// </summary>
public sealed class UnsupportedDeviceCalendarSource : IDeviceCalendarSource
{
    /// <inheritdoc />
    public Task<IReadOnlyList<Appointment>?> GetAppointmentsAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Appointment>?>(null);
}
