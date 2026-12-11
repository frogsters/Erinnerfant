using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Calendar;

/// <summary>
/// Combines device calendar appointments with appointments stored locally in the app.
/// Falls back to local appointments only if the device calendar is unavailable or access is denied.
/// </summary>
public sealed class CalendarService : ICalendarService
{
    private readonly IDeviceCalendarSource _deviceCalendar;
    private readonly IDatabaseService _database;
    private readonly IFeatureFlagService _features;
    private readonly ILogger<CalendarService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CalendarService"/> class.
    /// </summary>
    public CalendarService(
        IDeviceCalendarSource deviceCalendar,
        IDatabaseService database,
        IFeatureFlagService features,
        ILogger<CalendarService> logger)
    {
        _deviceCalendar = deviceCalendar;
        _database = database;
        _features = features;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Appointment>> GetUpcomingAppointmentsAsync(
        DateTime from,
        int days,
        CancellationToken cancellationToken = default) =>
        GetAppointmentsAsync(from, from.Date.AddDays(days), cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Appointment>> GetAppointmentsAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        var local = await _database.GetAppointmentsAsync(from, to);

        IReadOnlyList<Appointment>? device = null;
        try
        {
            if (_features.IsEnabled(FeatureNames.DeviceCalendar))
            {
                device = await _deviceCalendar.GetAppointmentsAsync(from, to, cancellationToken);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Reading the device calendar failed; using local appointments only");
        }

        if (device is null)
        {
            return local;
        }

        return local.Concat(device).OrderBy(a => a.DateTime).ToList();
    }
}
