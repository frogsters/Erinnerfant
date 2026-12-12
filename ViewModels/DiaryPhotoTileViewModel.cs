using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// A frameless, horizontally swipeable photo tile: the photos of a day or part of a day, or the single preview inside an
/// expanded entry. A tap opens the fullscreen view.
/// </summary>
public sealed partial class DiaryPhotoTileViewModel
{
    private readonly Action<IReadOnlyList<DiaryPhotoViewModel>, int> _open;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiaryPhotoTileViewModel"/> class.
    /// </summary>
    /// <param name="title">The title, e.g. "Vormittag · Freitag, 11. Dezember"; empty for a preview inside an entry.</param>
    /// <param name="photos">The photos in chronological order.</param>
    /// <param name="hiddenPhotoCount">The photos left out by the cap of the tile.</param>
    /// <param name="open">Opens the fullscreen view on the photos at an index.</param>
    public DiaryPhotoTileViewModel(string title, IReadOnlyList<DiaryPhotoViewModel> photos, int hiddenPhotoCount, Action<IReadOnlyList<DiaryPhotoViewModel>, int> open)
    {
        ArgumentNullException.ThrowIfNull(photos);
        Title = title;
        Photos = photos;
        HiddenPhotoCount = hiddenPhotoCount;
        _open = open;
        foreach (var photo in photos)
        {
            photo.Tile = this;
        }
    }

    /// <summary>Gets the title.</summary>
    public string Title { get; }

    /// <summary>Gets a value indicating whether the title is shown.</summary>
    public bool HasTitle => !string.IsNullOrEmpty(Title);

    /// <summary>Gets the photos.</summary>
    public IReadOnlyList<DiaryPhotoViewModel> Photos { get; }

    /// <summary>Gets the photos left out by the cap of the tile.</summary>
    public int HiddenPhotoCount { get; }

    /// <summary>Gets a value indicating whether the "Mehr" hint of the tile is shown.</summary>
    public bool HasMore => HiddenPhotoCount > 0;

    /// <summary>Gets the "Mehr" hint, e.g. "+4 weitere Fotos".</summary>
    public string MoreText => string.Format(AppResources.DiaryMorePhotosFormat, HiddenPhotoCount);

    /// <summary>Gets the number of photos, e.g. "5 Fotos".</summary>
    public string CountText => Photos.Count == 1
        ? AppResources.DiaryPhotoCountOne
        : string.Format(AppResources.DiaryPhotoCountFormat, Photos.Count + HiddenPhotoCount);

    /// <summary>Opens the fullscreen view on <paramref name="photo"/>, or on the first photo.</summary>
    [RelayCommand]
    private void Open(DiaryPhotoViewModel? photo)
    {
        if (Photos.Count == 0)
        {
            return;
        }

        var index = photo is null ? 0 : Math.Max(0, IndexOf(photo));
        _open(Photos, index);
    }

    private int IndexOf(DiaryPhotoViewModel photo)
    {
        for (var i = 0; i < Photos.Count; i++)
        {
            if (ReferenceEquals(Photos[i], photo))
            {
                return i;
            }
        }

        return -1;
    }
}
