using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// One phone number of a <see cref="SocialContact"/> with its match key, so calls are assigned by an
/// index lookup regardless of how the number is formatted.
/// </summary>
public class ContactPhoneNumber
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the contact the number belongs to.</summary>
    [Indexed]
    public Guid ContactId { get; set; }

    /// <summary>Gets or sets the number as stored in the address book.</summary>
    public string Number { get; set; } = string.Empty;

    /// <summary>Gets or sets the formatting-independent key calls are matched by.</summary>
    [Indexed]
    public string MatchKey { get; set; } = string.Empty;
}
