using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Localized names and icons of contact groups and importance ratings. The importance is shown only as
/// an icon, never as a number; its name is used for screen readers.
/// </summary>
public static class ContactPresentation
{
    /// <summary>Gets the social groups in display order.</summary>
    public static IReadOnlyList<ContactGroup> Groups { get; } = [ContactGroup.Family, ContactGroup.Friends, ContactGroup.Acquaintances];

    /// <summary>Gets the importance ratings in display order.</summary>
    public static IReadOnlyList<ContactImportance> Importances { get; } = [ContactImportance.Unmarked, ContactImportance.Star, ContactImportance.Heart];

    /// <summary>Gets the localized name of a group, or of "no group" for <c>null</c>.</summary>
    public static string GetGroupTitle(ContactGroup? group) => group switch
    {
        ContactGroup.Family => AppResources.ContactGroupFamily,
        ContactGroup.Friends => AppResources.ContactGroupFriends,
        ContactGroup.Acquaintances => AppResources.ContactGroupAcquaintances,
        _ => AppResources.ContactGroupNone
    };

    /// <summary>Gets the glyph shown next to a contact; empty for unmarked contacts.</summary>
    public static string GetImportanceGlyph(ContactImportance importance) => importance switch
    {
        ContactImportance.Heart => Icons.Heart,
        ContactImportance.Star => Icons.Star,
        _ => string.Empty
    };

    /// <summary>Gets the glyph of an importance in the selection, where unmarked needs a symbol too.</summary>
    public static string GetImportanceChoiceGlyph(ContactImportance importance) =>
        importance == ContactImportance.Unmarked ? Icons.Unmarked : GetImportanceGlyph(importance);

    /// <summary>Gets the name of an importance announced by screen readers.</summary>
    public static string GetImportanceName(ContactImportance importance) => importance switch
    {
        ContactImportance.Heart => AppResources.ContactImportanceHeart,
        ContactImportance.Star => AppResources.ContactImportanceStar,
        _ => AppResources.ContactImportanceUnmarked
    };
}
