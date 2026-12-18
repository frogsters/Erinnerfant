namespace Erinnerfant.ViewModels;

/// <summary>What a row of the contacts page shows (issue #146).</summary>
public enum ContactBookRowKind
{
    /// <summary>The heading of a group or of the other contacts.</summary>
    Header,

    /// <summary>A contact tile.</summary>
    Contact,

    /// <summary>A short hint, e.g. that nothing was found.</summary>
    Message,

    /// <summary>The hint to allow reading the address book, with its button.</summary>
    Permission
}

/// <summary>
/// One row of the virtualized contacts page (issue #146): a heading, a contact tile, a hint or the permission card.
/// </summary>
public sealed class ContactBookRowViewModel
{
    private ContactBookRowViewModel(ContactBookRowKind kind, string text, ContactBookItemViewModel? item)
    {
        Kind = kind;
        Text = text;
        Item = item;
    }

    /// <summary>Gets what the row shows.</summary>
    public ContactBookRowKind Kind { get; }

    /// <summary>Gets the heading or hint text.</summary>
    public string Text { get; }

    /// <summary>Gets the contact of a contact row, otherwise <c>null</c>.</summary>
    public ContactBookItemViewModel? Item { get; }

    /// <summary>Creates a heading row.</summary>
    public static ContactBookRowViewModel Header(string title) => new(ContactBookRowKind.Header, title, null);

    /// <summary>Creates a hint row.</summary>
    public static ContactBookRowViewModel Message(string text) => new(ContactBookRowKind.Message, text, null);

    /// <summary>Creates the permission row.</summary>
    public static ContactBookRowViewModel Permission() => new(ContactBookRowKind.Permission, string.Empty, null);

    /// <summary>Creates a contact row.</summary>
    public static ContactBookRowViewModel Contact(ContactBookItemViewModel item) => new(ContactBookRowKind.Contact, string.Empty, item);
}
