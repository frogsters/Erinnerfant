using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models.Galleries;
using Erinnerfant.Services;
using Erinnerfant.Services.Galleries;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Senior overview of curated memory galleries showing large calm tiles with cover photo, title and photo count (issue #128).
/// </summary>
public sealed partial class GalleriesViewModel : ViewModelBase
{
    private readonly IPhotoGalleryService _galleries;
    private readonly INavigationService _navigation;

    [ObservableProperty]
    private bool hasNoGalleries = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="GalleriesViewModel"/> class.
    /// </summary>
    public GalleriesViewModel(
        IPhotoGalleryService galleries,
        INavigationService navigation,
        ILogger<GalleriesViewModel> logger)
        : base(logger)
    {
        _galleries = galleries;
        _navigation = navigation;
    }

    /// <summary>Gets the gallery tiles in display order.</summary>
    public ObservableCollection<GalleryTileViewModel> Galleries { get; } = [];

    /// <summary>Loads all curated galleries; called whenever the page appears.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        var summaries = await _galleries.GetGalleriesAsync();
        Galleries.Clear();
        foreach (var summary in summaries)
        {
            Galleries.Add(new GalleryTileViewModel(summary, OpenGalleryAsync));
        }

        HasNoGalleries = Galleries.Count == 0;
    });

    private Task OpenGalleryAsync(Guid galleryId) => RunSafeAsync(() =>
        _navigation.PushAsync(Routes.GalleryViewer, GalleryNavigation.CreateParameters(galleryId)));
}

/// <summary>One calm gallery tile on <see cref="GalleriesViewModel"/> (issue #128).</summary>
public sealed partial class GalleryTileViewModel
{
    private readonly GallerySummary _summary;
    private readonly Func<Guid, Task> _open;

    /// <summary>
    /// Initializes a new instance of the <see cref="GalleryTileViewModel"/> class.
    /// </summary>
    public GalleryTileViewModel(GallerySummary summary, Func<Guid, Task> open)
    {
        _summary = summary;
        _open = open;
    }

    /// <summary>Gets the gallery identifier.</summary>
    public Guid Id => _summary.Gallery.Id;

    /// <summary>Gets the gallery title.</summary>
    public string Title => _summary.Gallery.Title;

    /// <summary>Gets the cover photo path, if any.</summary>
    public string? CoverFilePath => _summary.CoverFilePath;

    /// <summary>Gets a value indicating whether the tile has a cover photo.</summary>
    public bool HasCover => !string.IsNullOrEmpty(CoverFilePath);

    /// <summary>Gets a value indicating whether the tile falls back to the gallery icon.</summary>
    public bool HasNoCover => !HasCover;

    /// <summary>Gets the formatted photo count.</summary>
    public string PhotoCountText => GalleryManagementItemViewModel.FormatPhotoCount(_summary.PhotoCount);

    /// <summary>Gets the accessible description for screen readers.</summary>
    public string AccessibleDescription => $"{Title}, {PhotoCountText}";

    [RelayCommand]
    private Task OpenAsync() => _open(Id);
}
