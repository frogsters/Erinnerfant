using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>A contact matching the digits typed on the dialpad (issue #97); tapping it puts its number on the dialpad.</summary>
public sealed class DialSuggestionViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DialSuggestionViewModel"/> class.
    /// </summary>
    /// <param name="name">Display name of the contact.</param>
    /// <param name="number">The matching number as stored.</param>
    /// <param name="displayNumber">The number formatted for reading.</param>
    /// <param name="pick">Puts the number on the dialpad.</param>
    /// <param name="photoUri">URI or path of the contact photo, or <c>null</c>.</param>
    public DialSuggestionViewModel(
        string name,
        string number,
        string displayNumber,
        Action<DialSuggestionViewModel> pick,
        string? photoUri = null)
    {
        ArgumentNullException.ThrowIfNull(pick);
        Name = name;
        Number = number;
        DisplayNumber = displayNumber;
        PhotoUri = photoUri;
        PickCommand = new RelayCommand(() => pick(this));
    }

    /// <summary>Gets the display name of the contact.</summary>
    public string Name { get; }

    /// <summary>Gets the matching number as stored.</summary>
    public string Number { get; }

    /// <summary>Gets the number formatted for reading.</summary>
    public string DisplayNumber { get; }

    /// <summary>Gets the URI or path of the contact photo, or <c>null</c>.</summary>
    public string? PhotoUri { get; }

    /// <summary>Gets a value indicating whether the contact has a photo to display.</summary>
    public bool HasPhoto => !string.IsNullOrWhiteSpace(PhotoUri);

    /// <summary>Gets the text read by the screen reader.</summary>
    public string AccessibleName => string.Format(AppResources.DialpadSuggestionFormat, Name, DisplayNumber);

    /// <summary>Gets the command that puts the number on the dialpad.</summary>
    public IRelayCommand PickCommand { get; }
}
