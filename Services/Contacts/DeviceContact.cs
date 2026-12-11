namespace Erinnerfant.Services.Contacts;

/// <summary>One contact as read from the device address book; not stored by the app as is.</summary>
/// <param name="DeviceContactId">Stable id of the contact in the address book.</param>
/// <param name="DisplayName">Display name.</param>
/// <param name="PhoneNumbers">Phone numbers as entered in the address book.</param>
/// <param name="Email">Primary e-mail address, or <c>null</c>.</param>
/// <param name="PhotoUri">URI of the contact photo, or <c>null</c>.</param>
public sealed record DeviceContact(
    string DeviceContactId,
    string DisplayName,
    IReadOnlyList<string> PhoneNumbers,
    string? Email = null,
    string? PhotoUri = null);
