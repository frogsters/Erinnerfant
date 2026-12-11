namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Suggests, gently and without pressure, to call contacts the senior has not spoken to for a while.
/// </summary>
public interface IContactReminderService
{
    /// <summary>
    /// Gets the due reminders, most overdue first; empty while the Contacts feature is off. Never throws.
    /// </summary>
    /// <param name="maxCount">Maximum number of reminders.</param>
    /// <param name="cancellationToken">Cancels refreshing the last calls.</param>
    Task<IReadOnlyList<ContactReminder>> GetDueRemindersAsync(int maxCount, CancellationToken cancellationToken = default);
}
