using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One photo of a diary tile: the tile shows the cached preview, the fullscreen view the original.
/// </summary>
public sealed partial class DiaryPhotoViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDisplaySource))]
    private string? displaySource;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiaryPhotoViewModel"/> class.
    /// </summary>
    /// <param name="source">The file path or content URI of the original.</param>
    /// <param name="localTime">When the photo was taken.</param>
    public DiaryPhotoViewModel(string source, DateTime localTime)
    {
        Source = source;
        LocalTime = localTime;
    }

    /// <summary>Gets the file path or content URI of the original, loaded only for the fullscreen view.</summary>
    public string Source { get; }

    /// <summary>Gets when the photo was taken.</summary>
    public DateTime LocalTime { get; }

    /// <summary>Gets a value indicating whether a preview is shown; until then the tile shows its calm background.</summary>
    public bool HasDisplaySource => !string.IsNullOrEmpty(DisplaySource);

    /// <summary>Gets a value indicating whether the cached preview is shown.</summary>
    public bool HasThumbnail { get; private set; }

    /// <summary>Gets or sets the tile showing the photo, which opens the fullscreen view.</summary>
    internal DiaryPhotoTileViewModel? Tile { get; set; }

    /// <summary>Shows the cached preview.</summary>
    public void ShowThumbnail(string path)
    {
        HasThumbnail = true;
        DisplaySource = path;
    }

    /// <summary>Opens the fullscreen view on this photo.</summary>
    [RelayCommand]
    private void Open() => Tile?.OpenCommand.Execute(this);

    /// <summary>Shows the original where no preview can be generated.</summary>
    public void ShowOriginal()
    {
        if (!HasThumbnail)
        {
            DisplaySource = Source;
        }
    }
}
