using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Erinnerfant.ViewModels;

/// <summary>One large answer chip of the "Erinnerungs-Quiz" (issue #49).</summary>
public sealed partial class RecallQuizOptionViewModel : ObservableObject
{
    private readonly Action<RecallQuizOptionViewModel> _choose;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRevealedCorrect), nameof(IsChosenWrong))]
    private RecallQuizOptionState state;

    /// <summary>
    /// Initializes a new instance of the <see cref="RecallQuizOptionViewModel"/> class.
    /// </summary>
    /// <param name="index">The index of the option in its prompt.</param>
    /// <param name="text">The option text.</param>
    /// <param name="choose">Takes the option as the answer.</param>
    public RecallQuizOptionViewModel(int index, string text, Action<RecallQuizOptionViewModel> choose, string? imagePath = null)
    {
        _choose = choose;
        Index = index;
        Text = text;
        ImagePath = imagePath;
    }

    /// <summary>Gets the index of the option in its prompt.</summary>
    public int Index { get; }

    /// <summary>Gets the option text.</summary>
    public string Text { get; }

    /// <summary>Gets the optional local image file path for picture-match options (issue #142).</summary>
    public string? ImagePath { get; }

    /// <summary>Gets a value indicating whether this option renders a photo.</summary>
    public bool HasImage => !string.IsNullOrEmpty(ImagePath);

    /// <summary>Gets a value indicating whether the option is shown as the right answer.</summary>
    public bool IsRevealedCorrect => State == RecallQuizOptionState.Correct;

    /// <summary>Gets a value indicating whether the option was chosen but is wrong.</summary>
    public bool IsChosenWrong => State == RecallQuizOptionState.Wrong;

    /// <summary>Takes the option as the answer.</summary>
    [RelayCommand]
    private void Choose() => _choose(this);
}

/// <summary>How an answer chip is shown after the answer.</summary>
public enum RecallQuizOptionState
{
    /// <summary>Not answered yet, or neither chosen nor right.</summary>
    Neutral,

    /// <summary>The right answer.</summary>
    Correct,

    /// <summary>The chosen wrong answer.</summary>
    Wrong
}
