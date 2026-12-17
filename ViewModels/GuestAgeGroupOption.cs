using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.ViewModels;

/// <summary>One age range a guest can pick as a picture button on the "Wer spielt?" screen (issues #94, #115).</summary>
public sealed partial class GuestAgeGroupOption
{
    private readonly Func<AgeGroup, Task> _choose;

    /// <summary>
    /// Initializes a new instance of the <see cref="GuestAgeGroupOption"/> class.
    /// </summary>
    /// <param name="group">The age range.</param>
    /// <param name="choose">Starts the guest's game with the range.</param>
    public GuestAgeGroupOption(AgeGroup group, Func<AgeGroup, Task> choose)
    {
        Group = group;
        _choose = choose;
        (Title, Image) = group switch
        {
            { MinAge: 0 } => (AppResources.GuestAgeChildren, "guest_age_children.png"),
            { MinAge: 18 } => (AppResources.GuestAgeAdults, "guest_age_adults.png"),
            { MinAge: 60 } => (AppResources.GuestAge60To79, "guest_age_60_79.png"),
            _ => (AppResources.GuestAge80Plus, "guest_age_80_plus.png")
        };
    }

    /// <summary>Gets the age range.</summary>
    public AgeGroup Group { get; }

    /// <summary>Gets the text of the button, e.g. "Kinder und Jugendliche".</summary>
    public string Title { get; }

    /// <summary>Gets the comic portrait of the button, an image bundled below <c>Resources/Raw/age</c>.</summary>
    public string Image { get; }

    [RelayCommand]
    private Task Choose() => _choose(Group);
}
