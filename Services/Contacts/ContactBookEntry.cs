using Erinnerfant.Models;

namespace Erinnerfant.Services.Contacts;

/// <summary>
/// A contact on the contacts page (issue #119): an Erinnerfant contact with its group, or another entry of the device address book.
/// </summary>
public sealed class ContactBookEntry : IContactSearchable
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ContactBookEntry"/> class.
    /// </summary>
    /// <param name="deviceContactId">The stable id of the contact in the device address book.</param>
    /// <param name="contactId">The id of the Erinnerfant contact, or <c>null</c> for another address book entry.</param>
    /// <param name="displayName">The name from the address book; for an entry without a name usually its number.</param>
    /// <param name="phoneNumbers">The different phone numbers.</param>
    /// <param name="group">The group of an Erinnerfant contact, or <c>null</c>.</param>
    /// <param name="photoUri">The URI of the contact photo, or <c>null</c>.</param>
    public ContactBookEntry(
        string deviceContactId,
        Guid? contactId,
        string displayName,
        IReadOnlyList<string> phoneNumbers,
        ContactGroup? group,
        string? photoUri = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(deviceContactId);
        ArgumentNullException.ThrowIfNull(phoneNumbers);
        DeviceContactId = deviceContactId;
        ContactId = contactId;
        DisplayName = displayName?.Trim() ?? string.Empty;
        PhoneNumbers = phoneNumbers;
        Group = group;
        PhotoUri = photoUri;
        HasName = HasRealName(DisplayName, phoneNumbers);
        SearchText = ContactPickerSearch.BuildSearchText(DisplayName, string.Empty, phoneNumbers);
        PhoneDigits = ContactPickerSearch.BuildPhoneDigits(phoneNumbers);
    }

    /// <summary>Gets the stable id of the contact in the device address book.</summary>
    public string DeviceContactId { get; }

    /// <summary>Gets the id of the Erinnerfant contact, or <c>null</c> for another address book entry.</summary>
    public Guid? ContactId { get; }

    /// <summary>Gets the name from the address book; see <see cref="HasName"/>.</summary>
    public string DisplayName { get; }

    /// <summary>Gets the different phone numbers.</summary>
    public IReadOnlyList<string> PhoneNumbers { get; }

    /// <summary>Gets the group of an Erinnerfant contact, or <c>null</c>.</summary>
    public ContactGroup? Group { get; }

    /// <summary>Gets the URI of the contact photo, or <c>null</c>.</summary>
    public string? PhotoUri { get; }

    /// <summary>Gets a value indicating whether this is an Erinnerfant contact with a group, not just an address book entry.</summary>
    public bool IsAppContact => ContactId is not null && Group is not null;

    /// <summary>
    /// Gets a value indicating whether the entry has a real name. The address book uses the number as the name of an entry
    /// without one; such an entry is shown with its number once instead of twice.
    /// </summary>
    public bool HasName { get; }

    /// <inheritdoc />
    public string SearchText { get; }

    /// <inheritdoc />
    public string PhoneDigits { get; }

    /// <summary>Gets a value indicating whether <paramref name="name"/> is a real name rather than empty or one of the numbers.</summary>
    public static bool HasRealName(string? name, IEnumerable<string> phoneNumbers)
    {
        ArgumentNullException.ThrowIfNull(phoneNumbers);
        return !string.IsNullOrWhiteSpace(name)
            && !phoneNumbers.Any(n => string.Equals(n.Trim(), name.Trim(), StringComparison.Ordinal) || PhoneNumberMatcher.AreSame(n, name));
    }
}
