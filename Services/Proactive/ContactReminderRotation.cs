using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Contacts;

namespace Erinnerfant.Services.Proactive;

/// <summary>
/// Pure rules of the contact reminders of the periodic worker (issue #22): a weighted random rotation, so the same
/// people are not always suggested first, and gently varied wording when only few contacts are due.
/// </summary>
public static class ContactReminderRotation
{
    /// <summary>Up to this many due contacts count as a small pool, whose reminders vary their wording.</summary>
    public const int SmallPoolSize = 3;

    /// <summary>
    /// Orders the due reminders randomly, weighted by how overdue a contact is and lowered for every recent suggestion
    /// (weighted random sampling by Efraimidis and Spirakis).
    /// </summary>
    /// <param name="reminders">The due reminders.</param>
    /// <param name="recentSuggestions">How often each contact was suggested within the rotation window.</param>
    /// <param name="random">The source of randomness.</param>
    /// <returns>The reminders in the order to suggest them.</returns>
    public static IReadOnlyList<ContactReminder> Order(
        IReadOnlyList<ContactReminder> reminders,
        IReadOnlyDictionary<Guid, int> recentSuggestions,
        IRandomProvider random)
    {
        ArgumentNullException.ThrowIfNull(reminders);
        ArgumentNullException.ThrowIfNull(recentSuggestions);
        ArgumentNullException.ThrowIfNull(random);

        return reminders
            .Select(reminder => (Reminder: reminder, Key: GetKey(reminder, recentSuggestions.GetValueOrDefault(reminder.ContactId), random)))
            .OrderByDescending(r => r.Key)
            .Select(r => r.Reminder)
            .ToList();
    }

    /// <summary>
    /// Words the reminder: in a small pool, a contact suggested before gets an alternating "schon wieder" phrasing instead
    /// of always repeating "schon lange nicht".
    /// </summary>
    /// <param name="reminder">The reminder with its default text.</param>
    /// <param name="previousSuggestions">How often the contact was suggested within the rotation window.</param>
    /// <param name="duePoolSize">How many contacts are due for a reminder.</param>
    public static string GetText(ContactReminder reminder, int previousSuggestions, int duePoolSize)
    {
        ArgumentNullException.ThrowIfNull(reminder);
        if (duePoolSize > SmallPoolSize || previousSuggestions <= 0)
        {
            return reminder.Text;
        }

        return (previousSuggestions % 3) switch
        {
            1 => string.Format(AppResources.ContactReminderAgainFormat, reminder.DisplayName),
            2 => string.Format(AppResources.ContactReminderAgainAltFormat, reminder.DisplayName),
            _ => reminder.Text
        };
    }

    private static double GetKey(ContactReminder reminder, int recentSuggestions, IRandomProvider random)
    {
        var weight = Math.Max(1, reminder.OverdueRatio) / (1 + recentSuggestions);

        // A uniform number in (0, 1], raised to 1/weight: heavier contacts tend to larger keys.
        var uniform = 1 - random.NextDouble();
        return Math.Pow(uniform, 1 / weight);
    }
}
