using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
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
    private readonly IPersonRepository? _people;
    private readonly IContactRepository? _contacts;
    private readonly IPlaceRepository? _places;
    private readonly IPhotoViewRepository? _photoViews;
    private readonly IPhotoViewTracker? _photoViewTracker;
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
        ILogger<GalleryEditViewModel> logger,
        IPersonRepository? people = null,
        IContactRepository? contacts = null,
        IPlaceRepository? places = null,
        IPhotoViewRepository? photoViews = null,
        IPhotoViewTracker? photoViewTracker = null)
        : base(adminSession, logger)
    {
        _galleries = galleries;
        _picker = picker;
        _dialogs = dialogs;
        _people = people;
        _contacts = contacts;
        _places = places;
        _photoViews = photoViews;
        _photoViewTracker = photoViewTracker;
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
            var allTags = (await _galleries.GetAllPhotoTagsAsync()).ToLookup(t => t.PhotoId);
            var excludedIds = _photoViews is null
                ? new HashSet<Guid>()
                : (await _photoViews.GetAllAsync()).Where(v => v.IsExcludedFromRiddle).Select(v => v.PhotoId).ToHashSet();

            Photos.Clear();
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var isCover = gallery.CoverPhotoId == item.Photo.Id || (!gallery.CoverPhotoId.HasValue && i == 0);
                var photoTags = allTags[item.Photo.Id]
                    .Select(t => new GalleryEditPhotoTagViewModel(t, RemoveTagAsync))
                    .ToList();
                Photos.Add(new GalleryEditPhotoViewModel(
                    item,
                    isCover,
                    canMoveUp: i > 0,
                    canMoveDown: i < items.Count - 1,
                    editCaption: EditCaptionAsync,
                    setCover: SetCoverAsync,
                    move: MovePhotoAsync,
                    delete: DeletePhotoAsync,
                    tags: photoTags,
                    isExcludedFromRiddle: excludedIds.Contains(item.Photo.Id),
                    addPersonTag: id => AddTagAsync(id, GalleryPhotoTagKind.Person),
                    addPlaceTag: id => AddTagAsync(id, GalleryPhotoTagKind.Place),
                    includeInRiddle: IncludeInRiddleAsync));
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

    private Task AddTagAsync(Guid photoId, GalleryPhotoTagKind kind) => RunAdminAsync(async () =>
    {
        var suggestions = new List<(string Label, Guid? ReferenceId)>();
        if (kind == GalleryPhotoTagKind.Person)
        {
            if (_people is not null)
            {
                var people = await _people.GetPeopleAsync();
                suggestions.AddRange(people
                    .Where(p => !string.IsNullOrWhiteSpace(p.Name))
                    .Select(p => (p.Name.Trim(), (Guid?)p.Id)));
            }

            if (_contacts is not null)
            {
                var contacts = await _contacts.GetContactsAsync();
                suggestions.AddRange(contacts
                    .Where(c => !string.IsNullOrWhiteSpace(c.DisplayName))
                    .Select(c => (c.DisplayName.Trim(), (Guid?)c.Id)));
            }
        }
        else if (_places is not null)
        {
            var places = await _places.GetPlacesAsync();
            suggestions.AddRange(places
                .Where(p => !string.IsNullOrWhiteSpace(p.Name))
                .Select(p => (p.Name.Trim(), (Guid?)p.Id)));
        }

        var distinct = suggestions
            .GroupBy(s => s.Label, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(s => s.Label, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var newOption = kind == GalleryPhotoTagKind.Person
            ? AppResources.GalleryEditNewPersonOption
            : AppResources.GalleryEditNewPlaceOption;
        var title = kind == GalleryPhotoTagKind.Person
            ? AppResources.GalleryEditChoosePersonTitle
            : AppResources.GalleryEditChoosePlaceTitle;

        string? chosenLabel = null;
        Guid? chosenRef = null;
        if (distinct.Count > 0)
        {
            var options = distinct.Select(s => s.Label).Append(newOption).ToList();
            var picked = await _dialogs.ChooseAsync(title, AppResources.CommonCancel, options);
            if (string.IsNullOrWhiteSpace(picked))
            {
                return;
            }

            if (!string.Equals(picked, newOption, StringComparison.Ordinal))
            {
                var match = distinct.FirstOrDefault(s => string.Equals(s.Label, picked, StringComparison.OrdinalIgnoreCase));
                chosenLabel = match.Label ?? picked;
                chosenRef = match.ReferenceId;
            }
        }

        if (chosenLabel is null)
        {
            var promptMsg = kind == GalleryPhotoTagKind.Person
                ? AppResources.GalleryEditNewPersonMessage
                : AppResources.GalleryEditNewPlaceMessage;
            var entered = await _dialogs.PromptAsync(title, promptMsg, AppResources.GalleryEditTagAccept, AppResources.CommonCancel);
            if (string.IsNullOrWhiteSpace(entered))
            {
                return;
            }

            chosenLabel = entered.Trim();
        }

        await _galleries.AddPhotoTagAsync(photoId, kind, chosenLabel, chosenRef);
        await ReloadInternalAsync();
    });

    private Task RemoveTagAsync(Guid tagId) => RunAdminAsync(async () =>
    {
        await _galleries.RemovePhotoTagAsync(tagId);
        await ReloadInternalAsync();
    });

    private Task IncludeInRiddleAsync(Guid photoId) => RunAdminAsync(async () =>
    {
        if (_photoViewTracker is not null)
        {
            await _photoViewTracker.IncludeInRiddleAsync(photoId);
        }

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
    private readonly Func<Guid, Task>? _addPersonTag;
    private readonly Func<Guid, Task>? _addPlaceTag;
    private readonly Func<Guid, Task>? _includeInRiddle;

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
        Func<Guid, Task> delete,
        IReadOnlyList<GalleryEditPhotoTagViewModel>? tags = null,
        bool isExcludedFromRiddle = false,
        Func<Guid, Task>? addPersonTag = null,
        Func<Guid, Task>? addPlaceTag = null,
        Func<Guid, Task>? includeInRiddle = null)
    {
        _item = item;
        IsCover = isCover;
        CanMoveUp = canMoveUp;
        CanMoveDown = canMoveDown;
        _editCaption = editCaption;
        _setCover = setCover;
        _move = move;
        _delete = delete;
        Tags = tags ?? [];
        IsExcludedFromRiddle = isExcludedFromRiddle;
        _addPersonTag = addPersonTag;
        _addPlaceTag = addPlaceTag;
        _includeInRiddle = includeInRiddle;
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

    /// <summary>Gets the person and place tags attached to this photo (issue #140).</summary>
    public IReadOnlyList<GalleryEditPhotoTagViewModel> Tags { get; }

    /// <summary>Gets a value indicating whether the photo has at least one tag.</summary>
    public bool HasTags => Tags.Count > 0;

    /// <summary>Gets a value indicating whether the photo was excluded from the picture riddle via "Kenne ich nicht".</summary>
    public bool IsExcludedFromRiddle { get; }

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

    [RelayCommand]
    private Task AddPersonTagAsync() => _addPersonTag?.Invoke(Id) ?? Task.CompletedTask;

    [RelayCommand]
    private Task AddPlaceTagAsync() => _addPlaceTag?.Invoke(Id) ?? Task.CompletedTask;

    [RelayCommand]
    private Task IncludeInRiddleAsync() => _includeInRiddle?.Invoke(Id) ?? Task.CompletedTask;
}

/// <summary>One removable person or place tag chip inside <see cref="GalleryEditPhotoViewModel"/> (issue #140).</summary>
public sealed partial class GalleryEditPhotoTagViewModel
{
    private readonly Func<Guid, Task> _remove;

    /// <summary>
    /// Initializes a new instance of the <see cref="GalleryEditPhotoTagViewModel"/> class.
    /// </summary>
    public GalleryEditPhotoTagViewModel(GalleryPhotoTag tag, Func<Guid, Task> remove)
    {
        ArgumentNullException.ThrowIfNull(tag);
        Id = tag.Id;
        Kind = tag.Kind;
        Label = tag.Label;
        _remove = remove;
    }

    /// <summary>Gets the tag identifier.</summary>
    public Guid Id { get; }

    /// <summary>Gets whether the tag names a person or a place.</summary>
    public GalleryPhotoTagKind Kind { get; }

    /// <summary>Gets the tag label.</summary>
    public string Label { get; }

    /// <summary>Gets the chip caption including a clear remove indicator.</summary>
    public string DisplayText => $"{Label}  ×";

    /// <summary>Gets the accessibility description for removing this tag.</summary>
    public string RemoveDescription => string.Format(CultureInfo.CurrentCulture, AppResources.GalleryEditRemoveTagDescriptionFormat, Label);

    [RelayCommand]
    private Task RemoveAsync() => _remove(Id);
}
