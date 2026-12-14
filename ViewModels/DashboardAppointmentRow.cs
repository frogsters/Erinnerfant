namespace Erinnerfant.ViewModels;

/// <summary>
/// One line of the appointments widget (issue #100): the remaining time or day on the left, the title on the right.
/// </summary>
/// <param name="Id">The appointment shown.</param>
/// <param name="TimeText">The remaining time or the day and time, e.g. "in 25 Min." or "morgen 9:00".</param>
/// <param name="Title">The title of the appointment.</param>
/// <param name="IsPast">Whether the appointment of today has already started, so the line is struck through.</param>
/// <param name="AccessibleText">The line as one sentence for the screen reader.</param>
public sealed record DashboardAppointmentRow(Guid Id, string TimeText, string Title, bool IsPast, string AccessibleText);
