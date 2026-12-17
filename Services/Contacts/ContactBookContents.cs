using Erinnerfant.Models;

namespace Erinnerfant.Services.Contacts;

/// <summary>The Erinnerfant contacts of one group on the contacts page (issue #119).</summary>
/// <param name="Group">The group.</param>
/// <param name="Entries">Its active contacts, ordered by name.</param>
public sealed record ContactBookGroup(ContactGroup Group, IReadOnlyList<ContactBookEntry> Entries);

/// <summary>What the contacts page shows (issue #119).</summary>
/// <param name="Groups">The groups that have contacts, in the order of <see cref="ContactGroup"/>.</param>
/// <param name="Others">
/// The other address book entries, without the Erinnerfant contacts and without repeated entries; empty unless the admin
/// switched them on.
/// </param>
public sealed record ContactBookContents(IReadOnlyList<ContactBookGroup> Groups, IReadOnlyList<ContactBookEntry> Others)
{
    /// <summary>Gets nothing to show.</summary>
    public static ContactBookContents Empty { get; } = new([], []);
}
