using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models.Galleries;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Galleries;
using Erinnerfant.Services.Photos;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin view model for editing one curated gallery: title, game/widget sharing, adding photos, writing descriptions and choosing a cover (issue #128).
/// </summary>
public sealed partial class GalleryEditViewModel : AdminViewModelBase
{
    private readonly IPhotoGalleryService _galleries;
    private readonly IPhotoPicker _picker;
    private readonly IDialogService _dialogs;
    private Guid _galleryId;
    private PhotoGallery? _gallery;
    private bool _isLoading;

    [ObservableProperty]
    private string galleryTitle = AppResources.GalleryEditTitle;

    [ObservableProperty]
    private bool isEnabledForGames;

    [ObservableProperty]
    private bool showInDashboardWidget = true;

    [ObservableProperty]
    private bool hasNoPhotos = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusMessage))]
    private string? statusMessage;

    /// <summary>
    /// Initializes a new instance of the <see cref="GalleryEditViewModel"/> class.
    /// </summary>
    public GalleryEditViewModel(
        IPhotoGalleryService galleries,
        IPhotoPicker picker,
        IDialogService dialogs,
        IAdminSessionService adminSession,
        ILogger<GalleryEditViewModel> logger)
        : base(adminSession, logger)
    {
        _galleries = galleries;
        _picker = picker;
        _dialogs = dialogs;
    }

    /// <summary>Gets the photos in this gallery in display order.</summary>
    public ObservableCollection<GalleryEditPhotoViewModel> Photos { get; } = [];

    /// <summary>Gets a value indicating whether <see cref="StatusMessage"/> is shown.</summary>
    public bool HasStatusMessage => !string.IsNullOrEmpty(StatusMessage);

    /// <summary>Sets the gallery identifier to load.</summary>
    public void Initialize(Guid galleryId)
    {
        _galleryId = galleryId;
    }

    /// <summary>Loads the gallery details and all of its photos.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(ReloadInternalAsync);

    /// <summary>Prompts for a new gallery title and persists it.</summary>
    [RelayCommand]
    private Task RenameGalleryAsync() => RunAdminAsync(async () =>
    {
        if (_gallery is null)
        {
            return;
        }

        var next = await _dialogs.PromptAsync(
            AppResources.GalleryEditRenameTitle,
            AppResources.GalleryEditRenameMessage,
            AppResources.GalleryEditRenameAccept,
            AppResources.CommonCancel,
            _gallery.Title);
        if (string.IsNullOrWhiteSpace(next))
        {
            return;
        }

        _gallery.Title = next.Trim();
        await _galleries.UpdateGalleryAsync(_gallery);
        GalleryTitle = _gallery.Title;
    });

    /// <summary>Opens the system photo picker and imports the selected photos into this gallery.</summary>
    [RelayCommand]
    private Task AddPhotosAsync() => RunAdminAsync(async () =>
    {
        if (_gallery is null)
        {
            return;
        }

        StatusMessage = null;
        var files = await _picker.PickAsync();
        if (files.Count == 0)
        {
            return;
        }

        var result = await _galleries.AddPhotosAsync(_gallery.Id, files);
        await ReloadInternalAsync();
        StatusMessage = string.Format(CultureInfo.CurrentCulture, AppResources.GalleryEditImportResultFormat, result.Added.Count)
            + (result.Failed > 0
                ? " " + string.Format(CultureInfo.CurrentCulture, AppResources.GalleryEditImportFailedFormat, result.Failed)
                : string.Empty);
    });

    partial void OnIsEnabledForGamesChanged(bool value)
    {
        if (_isLoading || _gallery is null || _gallery.IsEnabledForGames == value)
        {
            return;
        }

        _gallery.IsEnabledForGames = value;
        _ = RunAdminAsync(() => _galleries.UpdateGalleryAsync(_gallery));
    }

    partial void OnShowInDashboardWidgetChanged(bool value)
    {
        if (_isLoading || _gallery is null || _gallery.ShowInDashboardWidget == value)
        {
            return;
        }

        _gallery.ShowInDashboardWidget = value;
        _ = RunAdminAsync(() => _galleries.UpdateGalleryAsync(_gallery));
    }

    private async Task ReloadInternalAsync()
    {
        if (_galleryId == Guid.Empty)
        {
            return;
        }

        _isLoading = true;
        try
        {
            var gallery = await _galleries.GetGalleryAsync(_galleryId);
            _gallery = gallery;
            if (gallery is null)
            {
                Photos.Clear();
                HasNoPhotos = true;
                return;
            }

            GalleryTitle = gallery.Title;
            IsEnabledForGames = gallery.IsEnabledForGames;
            ShowInDashboardWidget = gallery.ShowInDashboardWidget;

            var items = await _galleries.GetPhotosAsync(gallery.Id);
            Photos.Clear();
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var isCover = gallery.CoverPhotoId == item.Photo.Id || (!gallery.CoverPhotoId.HasValue && i == 0);
                Photos.Add(new GalleryEditPhotoViewModel(
                    item,
                    isCover,
                    canMoveUp: i > 0,
                    canMoveDown: i < items.Count - 1,
                    editCaption: EditCaptionAsync,
                    setCover: SetCoverAsync,
                    move: MovePhotoAsync,
                    delete: DeletePhotoAsync));
            }

            HasNoPhotos = Photos.Count == 0;
        }
        finally
        {
            _isLoading = false;
        }
    }

    private Task EditCaptionAsync(GalleryPhotoItem item) => RunAdminAsync(async () =>
    {
        var next = await _dialogs.PromptAsync(
            AppResources.GalleryEditCaptionTitle,
            AppResources.GalleryEditCaptionMessage,
            AppResources.GalleryEditCaptionAccept,
            AppResources.CommonCancel,
            item.Photo.Caption);
        if (next is null)
        {
            return;
        }

        await _galleries.UpdatePhotoCaptionAsync(item.Photo.Id, next);
        await ReloadInternalAsync();
    });

    private Task SetCoverAsync(Guid photoId) => RunAdminAsync(async () =>
    {
        if (_gallery is null)
        {
            return;
        }

        await _galleries.SetCoverPhotoAsync(_gallery.Id, photoId);
        await ReloadInternalAsync();
    });

    private Task MovePhotoAsync(Guid photoId, int offset) => RunAdminAsync(async () =>
    {
        if (_gallery is null)
        {
            return;
        }

        await _galleries.MovePhotoAsync(_gallery.Id, photoId, offset);
        await ReloadInternalAsync();
    });

    private Task DeletePhotoAsync(Guid photoId) => RunAdminAsync(async () =>
    {
        var confirmed = await _dialogs.ConfirmAsync(
            AppResources.GalleryEditDeletePhotoTitle,
            AppResources.GalleryEditDeletePhotoMessage,
            AppResources.GalleryEditDeletePhotoAccept,
            AppResources.CommonCancel);
        if (!confirmed)
        {
            return;
        }

        await _galleries.DeletePhotoAsync(photoId);
        await ReloadInternalAsync();
    });
}

/// <summary>One photo card inside <see cref="GalleryEditViewModel"/> (issue #128).</summary>
public sealed partial class GalleryEditPhotoViewModel
{
    private readonly GalleryPhotoItem _item;
    private readonly Func<GalleryPhotoItem, Task> _editCaption;
    private readonly Func<Guid, Task> _setCover;
    private readonly Func<Guid, int, Task> _move;
    private readonly Func<Guid, Task> _delete;

    /// <summary>
    /// Initializes a new instance of the <see cref="GalleryEditPhotoViewModel"/> class.
    /// </summary>
    public GalleryEditPhotoViewModel(
        GalleryPhotoItem item,
        bool isCover,
        bool canMoveUp,
        bool canMoveDown,
        Func<GalleryPhotoItem, Task> editCaption,
        Func<Guid, Task> setCover,
        Func<Guid, int, Task> move,
        Func<Guid, Task> delete)
    {
        _item = item;
        IsCover = isCover;
        CanMoveUp = canMoveUp;
        CanMoveDown = canMoveDown;
        _editCaption = editCaption;
        _setCover = setCover;
        _move = move;
        _delete = delete;
    }

    /// <summary>Gets the photo identifier.</summary>
    public Guid Id => _item.Photo.Id;

    /// <summary>Gets the local image file path.</summary>
    public string FilePath => _item.FilePath;

    /// <summary>Gets the caption or placeholder text.</summary>
    public string CaptionDisplay => string.IsNullOrWhiteSpace(_item.Photo.Caption)
        ? AppResources.GalleryEditCaptionPlaceholder
        : _item.Photo.Caption;

    /// <summary>Gets a value indicating whether the photo currently has a description.</summary>
    public bool HasCaption => !string.IsNullOrWhiteSpace(_item.Photo.Caption);

    /// <summary>Gets a value indicating whether this photo is the gallery cover.</summary>
    public bool IsCover { get; }

    /// <summary>Gets a value indicating whether this photo can be promoted to cover.</summary>
    public bool CanSetCover => !IsCover;

    /// <summary>Gets a value indicating whether this photo can move up.</summary>
    public bool CanMoveUp { get; }

    /// <summary>Gets a value indicating whether this photo can move down.</summary>
    public bool CanMoveDown { get; }

    [RelayCommand]
    private Task EditCaptionAsync() => _editCaption(_item);

    [RelayCommand(CanExecute = nameof(CanSetCover))]
    private Task SetCoverAsync() => _setCover(Id);

    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private Task MoveUpAsync() => _move(Id, -1);

    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private Task MoveDownAsync() => _move(Id, 1);

    [RelayCommand]
    private Task DeleteAsync() => _delete(Id);
}
