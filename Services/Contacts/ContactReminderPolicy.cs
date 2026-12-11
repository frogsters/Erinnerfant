using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Decides which contacts get a gentle call reminder and words it. The cadence is internal only: it is
/// never shown, and the texts speak of time in words instead of numbers.
/// </summary>
/// <remarks>
/// Only active contacts in a social group are considered. The time since the last call, or since the
/// import for contacts never called, is compared with the cadence of the contact's importance: hearts
/// are suggested sooner than stars, stars sooner than unmarked contacts.
/// </remarks>
public static class ContactReminderPolicy
{
    /// <summary>Gets the internal time after which a contact of the given importance is suggested for a call.</summary>
    public static TimeSpan GetCadence(ContactImportance importance) => importance switch
    {
        ContactImportance.Heart => TimeSpan.FromDays(7),
        ContactImportance.Star => TimeSpan.FromDays(14),
        _ => TimeSpan.FromDays(28)
    };

    /// <summary>
    /// Gets how far a contact is past its cadence, e.g. <c>1.5</c> for half a cadence overdue, or <c>null</c>
    /// if the contact is not due, inactive or in no social group.
    /// </summary>
    public static double? GetOverdueRatio(SocialContact contact, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(contact);
        if (!contact.IsActive || contact.Group is null)
        {
            return null;
        }

        var elapsed = nowUtc - (contact.LastCalledAtUtc ?? contact.CreatedAtUtc);
        var ratio = elapsed / GetCadence(contact.Importance);
        return ratio >= 1 ? ratio : null;
    }

    /// <summary>Gets the due contacts, most overdue first and closer contacts first on a tie.</summary>
    public static IReadOnlyList<SocialContact> SelectDue(IEnumerable<SocialContact> contacts, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        return contacts
            .Select(c => (Contact: c, Ratio: GetOverdueRatio(c, nowUtc)))
            .Where(c => c.Ratio is not null)
            .OrderByDescending(c => c.Ratio)
            .ThenByDescending(c => c.Contact.Importance)
            .ThenBy(c => c.Contact.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .Select(c => c.Contact)
            .ToList();
    }

    /// <summary>Words the reminder for a contact, speaking of the time since the last call in words.</summary>
    public static string GetText(SocialContact contact, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(contact);
        return contact.LastCalledAtUtc is { } lastCalled
            ? string.Format(AppResources.ContactReminderFormat, contact.DisplayName, DescribeTimeSince(nowUtc - lastCalled))
            : string.Format(AppResources.ContactReminderNeverCalledFormat, contact.DisplayName);
    }

    /// <summary>Describes a time span in words, e.g. "drei Wochen", rounding down so it never exaggerates.</summary>
    public static string DescribeTimeSince(TimeSpan elapsed) => elapsed.TotalDays switch
    {
        < 14 => AppResources.ContactReminderSinceOneWeek,
        < 21 => AppResources.ContactReminderSinceTwoWeeks,
        < 28 => AppResources.ContactReminderSinceThreeWeeks,
        < 60 => AppResources.ContactReminderSinceOneMonth,
        < 90 => AppResources.ContactReminderSinceTwoMonths,
        _ => AppResources.ContactReminderSinceLongTime
    };
}
