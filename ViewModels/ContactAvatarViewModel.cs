using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One contact widget on the start page (issue #29): a round photo or initials, the name, the group and the last call, on the page
/// background without a surrounding box. A tap calls, the three-dot button or a long press opens the shared action sheet (issue #64).
/// </summary>
public sealed partial class ContactAvatarViewModel : ActionMenuItemViewModel
{
    private readonly Func<Task> _call;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactAvatarViewModel"/> class.
    /// </summary>
    /// <param name="contact">The contact shown.</param>
    /// <param name="lastCallText">The last call as a phrase, e.g. "Gestern telefoniert"; empty if never called.</param>
    /// <param name="call">Calls the contact.</param>
    /// <param name="actions">The secondary actions of the menu.</param>
    /// <param name="coordinator">Keeps only one menu open.</param>
    public ContactAvatarViewModel(
        SocialContact contact,
        string lastCallText,
        Func<Task> call,
        IEnumerable<(string Title, string Glyph, Func<Task> Run)> actions,
        WidgetActionMenuViewModel coordinator)
        : base(coordinator)
    {
        ArgumentNullException.ThrowIfNull(contact);
        Id = contact.Id;
        Name = contact.DisplayName;
        PhotoUri = contact.PhotoUri;
        RoleText = contact.Group is null ? string.Empty : ContactPresentation.GetGroupTitle(contact.Group);
        LastCallText = lastCallText ?? string.Empty;
        Initials = ProactiveCardViewModel.GetInitials(contact.DisplayName);
        _call = call;
        SetMenuActions(actions);
    }

    private ContactAvatarViewModel(string label, Func<Task> open, WidgetActionMenuViewModel coordinator)
        : base(coordinator)
    {
        Name = label;
        Initials = string.Empty;
        RoleText = string.Empty;
        LastCallText = string.Empty;
        IsPhoneTile = true;
        _call = open;
    }

    /// <summary>
    /// Creates the phone tile of the contacts section (issue #98): it looks like a contact with a phone glyph instead of a
    /// photo and has no secondary actions.
    /// </summary>
    /// <param name="label">The name beneath the avatar.</param>
    /// <param name="open">Opens the phone app.</param>
    /// <param name="coordinator">Keeps only one menu open.</param>
    public static ContactAvatarViewModel CreatePhoneTile(string label, Func<Task> open, WidgetActionMenuViewModel coordinator)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(open);
        return new ContactAvatarViewModel(label, open, coordinator);
    }

    /// <summary>Gets the contact's id; empty for the phone tile.</summary>
    public Guid Id { get; }

    /// <summary>Gets a value indicating whether this is the phone tile instead of a contact.</summary>
    public bool IsPhoneTile { get; }

    /// <summary>Gets the display name.</summary>
    public string Name { get; }

    /// <summary>Gets the photo URI, or <c>null</c>.</summary>
    public string? PhotoUri { get; }

    /// <summary>Gets a value indicating whether a photo is shown over the initials.</summary>
    public bool HasPhoto => !string.IsNullOrWhiteSpace(PhotoUri);

    /// <summary>Gets a value indicating whether the initials stand in for a missing photo.</summary>
    public bool ShowsInitials => !HasPhoto && !IsPhoneTile;

    /// <summary>Gets up to two initials, shown when there is no photo.</summary>
    public string Initials { get; }

    /// <summary>Gets the group, e.g. "Familie"; empty for contacts without a group.</summary>
    public string RoleText { get; }

    /// <summary>Gets a value indicating whether a group is shown.</summary>
    public bool HasRole => RoleText.Length > 0;

    /// <summary>Gets the last call as a phrase, e.g. "Vor 3 Tagen telefoniert"; empty if the contact was never called.</summary>
    public string LastCallText { get; }

    /// <summary>Gets a value indicating whether the last call is shown.</summary>
    public bool HasLastCall => LastCallText.Length > 0;

    /// <inheritdoc />
    public override string MenuTitle => Name;

    /// <inheritdoc />
    public override string MenuSubtitle => RoleText;

    /// <inheritdoc />
    public override string AccessibleName => string.Join(", ", new[] { Name, RoleText, LastCallText }.Where(t => t.Length > 0));

    /// <summary>
    /// Gets a value indicating whether <paramref name="other"/> shows the same on the start page: the same contact, name,
    /// photo, group, last call and menu (issue #54), so a reload can keep this instance.
    /// </summary>
    public bool ShowsSameAs(ContactAvatarViewModel other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Id == other.Id
            && IsPhoneTile == other.IsPhoneTile
            && Name == other.Name
            && PhotoUri == other.PhotoUri
            && RoleText == other.RoleText
            && LastCallText == other.LastCallText
            && HasSameMenuAs(other);
    }

    /// <summary>Calls the contact.</summary>
    [RelayCommand]
    private Task CallAsync() => _call();
}
