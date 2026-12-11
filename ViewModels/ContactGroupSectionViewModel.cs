namespace Erinnerfant.ViewModels;

/// <summary>One social group with its contacts in the admin list.</summary>
/// <param name="Title">The localized group name.</param>
/// <param name="Contacts">The contacts of the group, active and inactive.</param>
public sealed record ContactGroupSectionViewModel(string Title, IReadOnlyList<ContactCardViewModel> Contacts)
{
    /// <summary>Gets a value indicating whether the group has no contacts yet.</summary>
    public bool IsEmpty => Contacts.Count == 0;
}
