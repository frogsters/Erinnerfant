using Erinnerfant.Models;

namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Assigns calls to <see cref="SocialContact"/>s: by phone number with <see cref="PhoneNumberMatcher"/>, or by
/// name for calls without a usable number.
/// </summary>
public sealed class ContactMatcher
{
    private readonly IReadOnlyList<ContactPhoneNumber> _numbers;
    private readonly IReadOnlyList<SocialContact> _contacts;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactMatcher"/> class.
    /// </summary>
    /// <param name="numbers">The candidate phone numbers, e.g. those found by the match keys of the calls.</param>
    /// <param name="contacts">The contacts matched by name; may be empty if no call needs a name match.</param>
    public ContactMatcher(IReadOnlyList<ContactPhoneNumber> numbers, IReadOnlyList<SocialContact> contacts)
    {
        ArgumentNullException.ThrowIfNull(numbers);
        ArgumentNullException.ThrowIfNull(contacts);
        _numbers = numbers;
        _contacts = contacts;
    }

    /// <summary>Gets a value indicating whether a call needs the contacts for a name match.</summary>
    public static bool NeedsNameMatch(string? phoneNumber, string? contactName) =>
        PhoneNumberMatcher.GetMatchKey(phoneNumber) is null && !string.IsNullOrWhiteSpace(contactName);

    /// <summary>
    /// Gets the ids of the contacts a call was with. A number matches every contact sharing it, e.g. a
    /// landline; a name matches only if exactly one contact has it, so namesakes never get each other's calls.
    /// </summary>
    public IReadOnlyList<Guid> Match(string? phoneNumber, string? contactName)
    {
        if (PhoneNumberMatcher.GetMatchKey(phoneNumber) is not null)
        {
            return _numbers
                .Where(n => PhoneNumberMatcher.AreSame(n.Number, phoneNumber))
                .Select(n => n.ContactId)
                .Distinct()
                .ToList();
        }

        if (string.IsNullOrWhiteSpace(contactName))
        {
            return [];
        }

        var trimmed = contactName.Trim();
        var matches = _contacts
            .Where(c => string.Equals(c.DisplayName, trimmed, StringComparison.CurrentCultureIgnoreCase))
            .Take(2)
            .ToList();
        return matches.Count == 1 ? [matches[0].Id] : [];
    }
}
