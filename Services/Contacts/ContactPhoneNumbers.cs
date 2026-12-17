using Erinnerfant.Models;

namespace Erinnerfant.Services.Contacts;

/// <summary>Creates the stored <see cref="ContactPhoneNumber"/>s of a contact, with the key for matching calls.</summary>
public static class ContactPhoneNumbers
{
    /// <summary>Creates the stored form of one number of a contact.</summary>
    public static ContactPhoneNumber Create(Guid contactId, string number) => new()
    {
        Id = Guid.NewGuid(),
        ContactId = contactId,
        Number = number,
        MatchKey = PhoneNumberMatcher.GetMatchKey(number) ?? string.Empty
    };
}
