using Erinnerfant.Models;

namespace Erinnerfant.Services;

/// <summary>
/// Abstraction for reading calendar appointments.
/// </summary>
public interface ICalendarService
{
    Task<List<Appointment>> GetUpcomingAppointmentsAsync(DateTime from, int days);
}

/// <summary>
/// Placeholder calendar service. Can be replaced with platform-specific implementation.
/// </summary>
public class CalendarService : ICalendarService
{
    public Task<List<Appointment>> GetUpcomingAppointmentsAsync(DateTime from, int days)
    {
        // MVP placeholder – later integrate with device calendar
        var sample = new List<Appointment>
        {
            new()
            {
                Id = Guid.NewGuid(),
                DateTime = from.AddDays(1).AddHours(10),
                Title = "Arzttermin",
                Location = "Praxis"
            },
            new()
            {
                Id = Guid.NewGuid(),
                DateTime = from.AddDays(2).AddHours(15),
                Title = "Kaffee mit Familie",
                Location = "Zuhause"
            }
        };

        return Task.FromResult(sample);
    }
}
