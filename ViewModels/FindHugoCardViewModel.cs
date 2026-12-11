using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One card of the "Finde Hugo" board: the portrait and name of a person when face up, the warm card back when face
/// down, and a green or red frame once it was turned while searching.
/// </summary>
public sealed partial class FindHugoCardViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFaceDown), nameof(AccessibleText))]
    private bool isFaceUp = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFound), nameof(IsMissed), nameof(AccessibleText))]
    private FindHugoCardState state;

    /// <summary>
    /// Initializes a new instance of the <see cref="FindHugoCardViewModel"/> class.
    /// </summary>
    /// <param name="index">The card, numbered row by row from 0.</param>
    /// <param name="name">The name of the person on the card.</param>
    /// <param name="photoFile">The local portrait file, or <c>null</c> to show the initials.</param>
    public FindHugoCardViewModel(int index, string name, string? photoFile)
    {
        Index = index;
        Name = name;
        PhotoFile = photoFile;
        Initials = string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => char.ToUpper(w[0], CultureInfo.CurrentCulture)));
    }

    /// <summary>Gets the card, numbered row by row from 0.</summary>
    public int Index { get; }

    /// <summary>Gets the name of the person on the card.</summary>
    public string Name { get; }

    /// <summary>Gets the local portrait file, or <c>null</c> if it could not be read.</summary>
    public string? PhotoFile { get; }

    /// <summary>Gets a value indicating whether a portrait is shown.</summary>
    public bool HasPhoto => !string.IsNullOrEmpty(PhotoFile);

    /// <summary>Gets the initials shown without a portrait.</summary>
    public string Initials { get; }

    /// <summary>Gets a value indicating whether the card back is shown.</summary>
    public bool IsFaceDown => !IsFaceUp;

    /// <summary>Gets a value indicating whether the card was turned and shows the person searched.</summary>
    public bool IsFound => State == FindHugoCardState.Found;

    /// <summary>Gets a value indicating whether the card was turned and shows somebody else.</summary>
    public bool IsMissed => State == FindHugoCardState.Missed;

    /// <summary>Gets the text screen readers read for the card.</summary>
    public string AccessibleText
    {
        get
        {
            var culture = CultureInfo.CurrentCulture;
            if (!IsFaceUp)
            {
                return string.Format(culture, AppResources.FindHugoCardHiddenFormat, Index + 1);
            }

            var text = string.Format(culture, AppResources.FindHugoCardFaceUpFormat, Index + 1, Name);
            return State switch
            {
                FindHugoCardState.Found => text + AppResources.FindHugoCardFoundSuffix,
                FindHugoCardState.Missed => text + AppResources.FindHugoCardMissedSuffix,
                _ => text
            };
        }
    }
}
