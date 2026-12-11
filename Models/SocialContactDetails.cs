namespace Erinnerfant.Models;

/// <summary>A <see cref="SocialContact"/> together with its phone numbers.</summary>
/// <param name="Contact">The contact.</param>
/// <param name="PhoneNumbers">The contact's phone numbers.</param>
public sealed record SocialContactDetails(SocialContact Contact, IReadOnlyList<ContactPhoneNumber> PhoneNumbers);
