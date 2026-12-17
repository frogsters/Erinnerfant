using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Contacts;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One contact tile of the contacts page (issue #119): tapping it calls; the edit button only shows while the admin allows editing.
/// An entry without a name shows its number once, as the title.
/// </summary>
public sealed class ContactBookItemViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ContactBookItemViewModel"/> class.
    /// </summary>
    /// <param name="entry">The contact.</param>
    /// <param name="title">The name, or the formatted number of an entry without a name.</param>
    /// <param name="detail">The formatted number or how many there are; empty if the title already is the number.</param>
    /// <param name="canEdit">Whether the edit button is shown.</param>
    /// <param name="call">Calls the contact.</param>
    /// <param name="edit">Opens the contact in the editor.</param>
    public ContactBookItemViewModel(
        ContactBookEntry entry,
        string title,
        string detail,
        bool canEdit,
        Func<ContactBookItemViewModel, Task> call,
        Func<ContactBookItemViewModel, Task> edit)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(call);
        ArgumentNullException.ThrowIfNull(edit);
        Entry = entry;
        Title = title;
        Detail = detail;
        CanEdit = canEdit;
        CallCommand = new AsyncRelayCommand(() => call(this));
        EditCommand = new AsyncRelayCommand(() => edit(this));
    }

    /// <summary>Gets the contact.</summary>
    public ContactBookEntry Entry { get; }

    /// <summary>Gets the name, or the formatted number of an entry without a name.</summary>
    public string Title { get; }

    /// <summary>Gets the formatted number or how many there are; empty if the title already is the number.</summary>
    public string Detail { get; }

    /// <summary>Gets a value indicating whether <see cref="Detail"/> is shown.</summary>
    public bool HasDetail => !string.IsNullOrEmpty(Detail);

    /// <summary>Gets the URI or path of the contact photo, or <c>null</c>.</summary>
    public string? PhotoUri => Entry.PhotoUri;

    /// <summary>Gets a value indicating whether the contact has a photo to display.</summary>
    public bool HasPhoto => !string.IsNullOrWhiteSpace(PhotoUri);

    /// <summary>Gets a value indicating whether the edit button is shown.</summary>
    public bool CanEdit { get; }

    /// <summary>Gets the screen reader text of the tile and its call button.</summary>
    public string CallDescription => string.Format(AppResources.PhonebookCallFormat, Title);

    /// <summary>Gets the screen reader text of the edit button.</summary>
    public string EditDescription => string.Format(AppResources.PhonebookOpenFormat, Title);

    /// <summary>Gets the command that calls the contact.</summary>
    public IAsyncRelayCommand CallCommand { get; }

    /// <summary>Gets the command that opens the editor.</summary>
    public IAsyncRelayCommand EditCommand { get; }
}
