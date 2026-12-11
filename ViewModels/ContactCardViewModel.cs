using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One contact in the admin list: name and importance icon, grayed out with a hint if the contact is no
/// longer in the address book.
/// </summary>
public partial class ContactCardViewModel
{
    private readonly Func<ContactCardViewModel, Task> _open;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactCardViewModel"/> class.
    /// </summary>
    /// <param name="contact">The contact shown.</param>
    /// <param name="open">Opens the contact for editing.</param>
    public ContactCardViewModel(SocialContact contact, Func<ContactCardViewModel, Task> open)
    {
        ArgumentNullException.ThrowIfNull(contact);
        Id = contact.Id;
        Name = contact.DisplayName;
        IsActive = contact.IsActive;
        ImportanceGlyph = ContactPresentation.GetImportanceGlyph(contact.Importance);
        AccessibleName = string.Join(
            ", ",
            new[]
            {
                Name,
                contact.Importance == ContactImportance.Unmarked ? null : ContactPresentation.GetImportanceName(contact.Importance),
                IsActive ? null : AppResources.ContactInactiveHint
            }.OfType<string>());
        _open = open;
    }

    /// <summary>Gets the contact's id.</summary>
    public Guid Id { get; }

    /// <summary>Gets the display name.</summary>
    public string Name { get; }

    /// <summary>Gets a value indicating whether the contact is still in the address book.</summary>
    public bool IsActive { get; }

    /// <summary>Gets the person symbol, crossed out for contacts no longer in the address book.</summary>
    public string Glyph => IsActive ? Icons.Person : Icons.PersonOff;

    /// <summary>Gets a value indicating whether the "no longer available" hint is shown.</summary>
    public bool IsInactive => !IsActive;

    /// <summary>Gets the importance glyph; empty for unmarked contacts.</summary>
    public string ImportanceGlyph { get; }

    /// <summary>Gets a value indicating whether an importance icon is shown.</summary>
    public bool HasImportance => ImportanceGlyph.Length > 0;

    /// <summary>Gets the text announced by screen readers: name, importance and state.</summary>
    public string AccessibleName { get; }

    [RelayCommand]
    private Task Open() => _open(this);
}
