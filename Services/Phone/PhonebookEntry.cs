using Erinnerfant.Services.Contacts;

namespace Erinnerfant.Services.Phone;

/// <summary>One contact of the device address book as listed in the phonebook of the phone page (issue #97).</summary>
public sealed class PhonebookEntry : IContactSearchable
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PhonebookEntry"/> class.
    /// </summary>
    /// <param name="id">Lookup key of the contact in the address book.</param>
    /// <param name="displayName">Display name.</param>
    /// <param name="phoneNumbers">Phone numbers as entered in the address book.</param>
    /// <param name="photoUri">URI of the contact photo, or <c>null</c>.</param>
    public PhonebookEntry(string id, string displayName, IReadOnlyList<string> phoneNumbers, string? photoUri = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentNullException.ThrowIfNull(phoneNumbers);
        Id = id;
        DisplayName = displayName ?? string.Empty;
        PhoneNumbers = phoneNumbers;
        PhotoUri = photoUri;
        SearchText = ContactPickerSearch.BuildSearchText(DisplayName, string.Empty, phoneNumbers);
        PhoneDigits = ContactPickerSearch.BuildPhoneDigits(phoneNumbers);
    }

    /// <summary>Gets the lookup key of the contact in the address book.</summary>
    public string Id { get; }

    /// <summary>Gets the display name.</summary>
    public string DisplayName { get; }

    /// <summary>Gets the phone numbers, each line only once.</summary>
    public IReadOnlyList<string> PhoneNumbers { get; }

    /// <summary>Gets the URI of the contact photo, or <c>null</c>.</summary>
    public string? PhotoUri { get; }

    /// <inheritdoc />
    public string SearchText { get; }

    /// <inheritdoc />
    public string PhoneDigits { get; }

    /// <summary>
    /// Creates the entry of an address book contact. A line stored twice, e.g. once by each synced account, is listed once.
    /// </summary>
    public static PhonebookEntry FromDeviceContact(DeviceContact contact)
    {
        ArgumentNullException.ThrowIfNull(contact);
        var numbers = new List<string>();
        var seen = new PhoneNumberIndex(includeExactText: true);
        foreach (var number in contact.PhoneNumbers.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim()))
        {
            if (!seen.Contains(number))
            {
                seen.Add(number);
                numbers.Add(number);
            }
        }

        return new PhonebookEntry(contact.DeviceContactId, contact.DisplayName, numbers, contact.PhotoUri);
    }
}
