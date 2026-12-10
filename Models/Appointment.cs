namespace Erinnerfant.Models;

/// <summary>
/// An appointment or calendar entry.
/// </summary>
public class Appointment
{
    public Guid Id { get; set; }

    public DateTime DateTime { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Location { get; set; }

    public bool IsConfirmed { get; set; }
}
