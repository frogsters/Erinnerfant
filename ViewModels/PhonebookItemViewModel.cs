using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Phone;

namespace Erinnerfant.ViewModels;

/// <summary>One contact in the phonebook of the phone page (issue #97).</summary>
public sealed class PhonebookItemViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PhonebookItemViewModel"/> class.
    /// </summary>
    /// <param name="entry">The contact.</param>
    /// <param name="detail">The number line shown under the name.</param>
    /// <param name="call">Calls the contact.</param>
    /// <param name="open">Opens the contact for editing.</param>
    public PhonebookItemViewModel(
        PhonebookEntry entry,
        string detail,
        Func<PhonebookItemViewModel, Task> call,
        Func<PhonebookItemViewModel, Task> open)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(call);
        ArgumentNullException.ThrowIfNull(open);
        Entry = entry;
        Detail = detail;
        CallCommand = new AsyncRelayCommand(() => call(this));
        OpenCommand = new AsyncRelayCommand(() => open(this));
    }

    /// <summary>Gets the contact.</summary>
    public PhonebookEntry Entry { get; }

    /// <summary>Gets the display name.</summary>
    public string Name => Entry.DisplayName;

    /// <summary>Gets the number line shown under the name: the number, or how many numbers there are.</summary>
    public string Detail { get; }

    /// <summary>Gets the text the screen reader reads for the call button.</summary>
    public string CallDescription => string.Format(AppResources.PhonebookCallFormat, Name);

    /// <summary>Gets the text the screen reader reads for the contact.</summary>
    public string OpenDescription => string.Format(AppResources.PhonebookOpenFormat, Name);

    /// <summary>Gets the command that calls the contact, asking for the number if it has several.</summary>
    public IAsyncRelayCommand CallCommand { get; }

    /// <summary>Gets the command that opens the contact for editing.</summary>
    public IAsyncRelayCommand OpenCommand { get; }
}
