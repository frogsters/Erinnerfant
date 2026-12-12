using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One animal sound on the result of the "Durchgerüttelt" that can be tapped to hear it again (issue #40): either a
/// searched sound or one the player named.
/// </summary>
public sealed partial class DiceQuizSampleViewModel : ObservableObject
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DiceQuizSampleViewModel"/> class.
    /// </summary>
    /// <param name="item">The animal item with its sound clip.</param>
    /// <param name="play">Plays the sample; it stops any sample that is still playing first.</param>
    public DiceQuizSampleViewModel(DiceQuizItem item, Func<DiceQuizSampleViewModel, Task> play)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(play);
        Item = item;
        PlayCommand = new AsyncRelayCommand(() => play(this));
    }

    /// <summary>Gets the animal item.</summary>
    public DiceQuizItem Item { get; }

    /// <summary>Gets the German animal name.</summary>
    public string Name => Item.Name;

    /// <summary>Gets the picture of the animal.</summary>
    public string Glyph => Item.Glyph ?? string.Empty;

    /// <summary>Gets the bundled sound clip, or <c>null</c>.</summary>
    public string? SoundAsset => Item.SoundAsset;

    /// <summary>Gets the command that plays the sample.</summary>
    public IAsyncRelayCommand PlayCommand { get; }

    /// <summary>Gets or sets a value indicating whether the sample is playing right now.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccessibleName))]
    private bool isPlaying;

    /// <summary>Gets the screen reader text: the action, or the state while the sample plays.</summary>
    public string AccessibleName => string.Format(
        System.Globalization.CultureInfo.CurrentCulture,
        IsPlaying ? AppResources.DiceQuizSamplePlayingDescriptionFormat : AppResources.DiceQuizSampleDescriptionFormat,
        Name);
}
