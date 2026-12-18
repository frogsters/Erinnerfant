using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models.Galleries;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Galleries;
using Erinnerfant.Services.Proactive;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Configurable start page photo widget showing randomly rotating memory photos from widget-enabled curated galleries (issue #128).
/// </summary>
/// <remarks>
/// Automatically rotates on page appear and on a gentle timer while visible, avoiding immediate repeats when at least two photos
/// exist. The timer is cleanly disposed when leaving the start page. When disabled or when no widget-enabled photos exist,
/// <see cref="IsAvailable"/> is <c>false</c> so the section takes no room.
/// </remarks>
public sealed partial class DashboardGalleryWidgetViewModel : ViewModelBase, IDisposable
{
    /// <summary>Calm interval between automatic photo rotations while the start page is visible.</summary>
    public static readonly TimeSpan RotationInterval = TimeSpan.FromSeconds(25);

    private readonly IPhotoGalleryService _galleries;
    private readonly IDashboardWidgetSettingsService _widgets;
    private readonly INavigationService _navigation;
    private readonly IUiDispatcher _dispatcher;
    private readonly TimeProvider _time;
    private readonly IRandomProvider _random;
    private IReadOnlyList<GalleryPhotoItem> _photos = [];
    private GalleryPhotoItem? _currentPhoto;
    private ITimer? _rotationTimer;
    private bool _isActive;

    [ObservableProperty]
    private bool isAvailable;

    [ObservableProperty]
    private string? currentPhotoPath;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCaption))]
    private string? currentCaption;

    [ObservableProperty]
    private string? currentGalleryTitle;

    [ObservableProperty]
    private string accessibleText = AppResources.DashboardGalleryTitle;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardGalleryWidgetViewModel"/> class.
    /// </summary>
    public DashboardGalleryWidgetViewModel(
        IPhotoGalleryService galleries,
        IDashboardWidgetSettingsService widgets,
        INavigationService navigation,
        IUiDispatcher dispatcher,
        TimeProvider time,
        IRandomProvider random,
        ILogger<DashboardGalleryWidgetViewModel> logger)
        : base(logger)
    {
        _galleries = galleries;
        _widgets = widgets;
        _navigation = navigation;
        _dispatcher = dispatcher;
        _time = time;
        _random = random;
    }

    /// <summary>Gets a value indicating whether the currently displayed photo has a non-empty description.</summary>
    public bool HasCaption => !string.IsNullOrWhiteSpace(CurrentCaption);

    /// <summary>Gets the identifier of the currently displayed photo, if any.</summary>
    public Guid? CurrentPhotoId => _currentPhoto?.Photo.Id;

    /// <summary>Gets the identifier of the gallery owning the currently displayed photo, if any.</summary>
    public Guid? CurrentGalleryId => _currentPhoto?.Photo.GalleryId;

    /// <summary>Starts the gentle rotation timer while the start page is visible.</summary>
    public void Activate()
    {
        if (_isActive)
        {
            return;
        }

        _isActive = true;
        _rotationTimer = _time.CreateTimer(
            _ => _dispatcher.Post(RotatePhoto),
            null,
            RotationInterval,
            RotationInterval);
    }

    /// <summary>Stops and disposes the rotation timer when leaving the start page.</summary>
    public void Deactivate()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _rotationTimer?.Dispose();
        _rotationTimer = null;
    }

    /// <summary>Loads widget-enabled gallery photos and picks a random photo (avoiding immediate repeat).</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        if (!_widgets.Current.ShowGalleryWidget)
        {
            Clear();
            return;
        }

        _photos = await _galleries.GetDashboardWidgetPhotosAsync();
        if (_photos.Count == 0)
        {
            Clear();
            return;
        }

        PickNextPhoto();
        IsAvailable = true;
    });

    /// <summary>Advances to another randomly chosen photo without repeating the current one when at least two photos exist.</summary>
    public void RotatePhoto()
    {
        if (!IsAvailable || _photos.Count < 2)
        {
            return;
        }

        PickNextPhoto();
    }

    /// <summary>Opens <see cref="Routes.GalleryViewer"/> directly at the currently shown photo.</summary>
    [RelayCommand]
    private Task OpenCurrentPhotoAsync() => RunSafeAsync(async () =>
    {
        if (_currentPhoto is null)
        {
            return;
        }

        await _navigation.PushAsync(
            Routes.GalleryViewer,
            GalleryNavigation.CreateParameters(_currentPhoto.Photo.GalleryId, _currentPhoto.Photo.Id));
    });

    /// <inheritdoc />
    public void Dispose() => Deactivate();

    private void PickNextPhoto()
    {
        if (_photos.Count == 0)
        {
            Clear();
            return;
        }

        GalleryPhotoItem chosen;
        if (_photos.Count == 1)
        {
            chosen = _photos[0];
        }
        else
        {
            var candidates = _currentPhoto is null
                ? _photos
                : _photos.Where(p => p.Photo.Id != _currentPhoto.Photo.Id).ToList();
            if (candidates.Count == 0)
            {
                candidates = _photos;
            }

            var raw = _random.NextDouble();
            var index = Math.Clamp((int)(raw * candidates.Count), 0, candidates.Count - 1);
            chosen = candidates[index];
        }

        _currentPhoto = chosen;
        CurrentPhotoPath = chosen.FilePath;
        CurrentCaption = string.IsNullOrWhiteSpace(chosen.Photo.Caption) ? null : chosen.Photo.Caption.Trim();
        CurrentGalleryTitle = chosen.GalleryTitle;
        AccessibleText = string.IsNullOrWhiteSpace(CurrentCaption)
            ? $"{AppResources.DashboardGalleryTitle}: {chosen.GalleryTitle}"
            : $"{AppResources.DashboardGalleryTitle}: {chosen.GalleryTitle}. {CurrentCaption}";
    }

    private void Clear()
    {
        _photos = [];
        _currentPhoto = null;
        CurrentPhotoPath = null;
        CurrentCaption = null;
        CurrentGalleryTitle = null;
        AccessibleText = AppResources.DashboardGalleryTitle;
        IsAvailable = false;
    }
}
