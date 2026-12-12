using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The fullscreen photo view of the diary. Its photos are only set while it is open, so the originals are loaded on the
/// tap and released again when it closes.
/// </summary>
public sealed partial class DiaryPhotoViewerViewModel : ObservableObject
{
    [ObservableProperty]
    private bool isOpen;

    [ObservableProperty]
    private IReadOnlyList<DiaryPhotoViewModel> photos = [];

    [ObservableProperty]
    private int position;

    /// <summary>Opens the view on <paramref name="photos"/> at <paramref name="index"/>.</summary>
    public void Open(IReadOnlyList<DiaryPhotoViewModel> photos, int index)
    {
        ArgumentNullException.ThrowIfNull(photos);
        if (photos.Count == 0)
        {
            return;
        }

        Photos = photos;
        Position = Math.Clamp(index, 0, photos.Count - 1);
        IsOpen = true;
    }

    /// <summary>Closes the view and releases the originals.</summary>
    [RelayCommand]
    private void Close()
    {
        IsOpen = false;
        Photos = [];
        Position = 0;
    }
}
