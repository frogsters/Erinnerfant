using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services;

/// <summary>
/// Calendar service returning fixed sample appointments until device calendar access is implemented (see #3).
/// </summary>
public sealed class SampleCalendarService : ICalendarService
{
    private readonly ILogger<SampleCalendarService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SampleCalendarService"/> class.
    /// </summary>
    public SampleCalendarService(ILogger<SampleCalendarService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Appointment>> GetUpcomingAppointmentsAsync(
        DateTime from,
        int days,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Returning sample appointments for {Days} days from {From:d}", days, from);

        var end = from.Date.AddDays(days);
        IReadOnlyList<Appointment> appointments = new List<Appointment>
        {
            new()
            {
                Id = Guid.NewGuid(),
                DateTime = from.Date.AddDays(1).AddHours(10),
                Title = "Arzttermin",
                Location = "Praxis"
            },
            new()
            {
                Id = Guid.NewGuid(),
                DateTime = from.Date.AddDays(2).AddHours(15),
                Title = "Kaffee mit Familie",
                Location = "Zuhause"
            }
        }
        .Where(a => a.DateTime >= from && a.DateTime < end)
        .OrderBy(a => a.DateTime)
        .ToList();

        return Task.FromResult(appointments);
    }
}
