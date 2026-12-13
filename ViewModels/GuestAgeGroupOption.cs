using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.ViewModels;

/// <summary>One age range a guest can pick on the "Wer spielt?" screen (issue #94).</summary>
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
        Title = AgeGroupPresentation.GetTitle(group);
    }

    /// <summary>Gets the age range.</summary>
    public AgeGroup Group { get; }

    /// <summary>Gets the text of the button.</summary>
    public string Title { get; }

    [RelayCommand]
    private Task Choose() => _choose(Group);
}
