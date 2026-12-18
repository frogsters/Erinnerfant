using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models.Galleries;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Galleries;
using Erinnerfant.Services.Speech;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Senior photo viewer for one curated memory gallery: large framed photo, big Previous/Next buttons,
/// readable description (hidden when empty) and manual read-aloud (never auto-reads) (issue #128).
/// </summary>
public sealed partial class GalleryViewerViewModel : ViewModelBase, IDisposable
{
    private readonly IPhotoGalleryService _galleries;
    private readonly ITextToSpeechService _speech;
    private readonly IPhotoViewTracker? _photoViewTracker;
    private readonly TimeProvider _timeProvider;
    private CancellationTokenSource? _viewTracking;
    private IReadOnlyList<GalleryPhotoItem> _photos = [];
    private Guid _galleryId;
    private Guid? _initialPhotoId;
    private int _currentIndex;
    private CancellationTokenSource? _reading;

    [ObservableProperty]
    private string galleryTitle = AppResources.GalleryViewerTitle;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPhoto), nameof(HasNoPhotos))]
    private string? currentPhotoPath;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCaption))]
    private string? caption;

    [ObservableProperty]
    private string counterText = string.Empty;

    [ObservableProperty]
    private bool hasMultiplePhotos;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PreviousCommand))]
    private bool canGoPrevious;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(NextCommand))]
    private bool canGoNext;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReadAloudButtonText))]
    private bool isReading;

    /// <summary>
    /// Initializes a new instance of the <see cref="GalleryViewerViewModel"/> class.
    /// </summary>
    public GalleryViewerViewModel(
        IPhotoGalleryService galleries,
        ITextToSpeechService speech,
        ILogger<GalleryViewerViewModel> logger,
        IPhotoViewTracker? photoViewTracker = null,
        TimeProvider? timeProvider = null)
        : base(logger)
    {
        _galleries = galleries;
        _speech = speech;
        _photoViewTracker = photoViewTracker;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>Gets a value indicating whether a photo is currently displayed.</summary>
    public bool HasPhoto => !string.IsNullOrEmpty(CurrentPhotoPath);

    /// <summary>Gets a value indicating whether the gallery has no available photos.</summary>
    public bool HasNoPhotos => !HasPhoto;

    /// <summary>Gets a value indicating whether the current photo has a non-empty description.</summary>
    public bool HasCaption => !string.IsNullOrWhiteSpace(Caption);

    /// <summary>Gets the caption of the manual read-aloud button.</summary>
    public string ReadAloudButtonText => IsReading
        ? AppResources.GalleryViewerStopReadingButton
        : AppResources.GalleryViewerReadAloudButton;

    /// <summary>Gets the current zero-based photo index.</summary>
    public int CurrentIndex => _currentIndex;

    /// <summary>Gets the total number of loaded photos in the gallery.</summary>
    public int PhotoCount => _photos.Count;

    /// <summary>Sets the gallery (and optional starting photo) to display.</summary>
    public void Initialize(Guid galleryId, Guid? initialPhotoId = null)
    {
        _galleryId = galleryId;
        _initialPhotoId = initialPhotoId;
    }

    /// <summary>Loads the gallery and its photos; never starts reading aloud automatically.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        StopReading();
        if (_galleryId == Guid.Empty)
        {
            _photos = [];
            ShowCurrent();
            return;
        }

        var gallery = await _galleries.GetGalleryAsync(_galleryId);
        GalleryTitle = gallery?.Title ?? AppResources.GalleryViewerTitle;
        _photos = await _galleries.GetPhotosAsync(_galleryId);

        _currentIndex = 0;
        if (_initialPhotoId.HasValue && _photos.Count > 0)
        {
            for (var i = 0; i < _photos.Count; i++)
            {
                if (_photos[i].Photo.Id == _initialPhotoId.Value)
                {
                    _currentIndex = i;
                    break;
                }
            }

            _initialPhotoId = null;
        }

        ShowCurrent();
    });

    /// <summary>Shows the previous photo in the gallery.</summary>
    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private void Previous()
    {
        if (_currentIndex <= 0)
        {
            return;
        }

        StopReading();
        _currentIndex--;
        ShowCurrent();
    }

    /// <summary>Shows the next photo in the gallery.</summary>
    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void Next()
    {
        if (_currentIndex >= _photos.Count - 1)
        {
            return;
        }

        StopReading();
        _currentIndex++;
        ShowCurrent();
    }

    /// <summary>Manually reads the current photo's description aloud, or stops an ongoing reading.</summary>
    [RelayCommand]
    private async Task ToggleReadAloudAsync()
    {
        if (IsReading)
        {
            StopReading();
            return;
        }

        if (!HasCaption)
        {
            return;
        }

        StopReading();
        var cts = new CancellationTokenSource();
        _reading = cts;
        IsReading = true;
        try
        {
            await _speech.SpeakAsync(Caption!, cts.Token);
        }
        catch (OperationCanceledException)
        {
            // Stopped by the user or by switching photos.
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Reading gallery photo caption aloud failed");
        }
        finally
        {
            if (ReferenceEquals(_reading, cts))
            {
                _reading = null;
                IsReading = false;
            }

            cts.Dispose();
        }
    }

    /// <summary>Stops any ongoing read-aloud immediately.</summary>
    public void StopReading()
    {
        var current = _reading;
        _reading = null;
        IsReading = false;
        if (current is not null)
        {
            try
            {
                current.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }

    /// <summary>Stops any pending photo-view timer when leaving the gallery viewer.</summary>
    public void StopViewTracking()
    {
        var current = _viewTracking;
        _viewTracking = null;
        if (current is not null)
        {
            try
            {
                current.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }

            current.Dispose();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        StopReading();
        StopViewTracking();
    }

    private void ShowCurrent()
    {
        StopViewTracking();
        if (_photos.Count == 0)
        {
            CurrentPhotoPath = null;
            Caption = null;
            CounterText = string.Empty;
            HasMultiplePhotos = false;
            CanGoPrevious = false;
            CanGoNext = false;
            return;
        }

        _currentIndex = Math.Clamp(_currentIndex, 0, _photos.Count - 1);
        var current = _photos[_currentIndex];
        CurrentPhotoPath = current.FilePath;
        Caption = string.IsNullOrWhiteSpace(current.Photo.Caption) ? null : current.Photo.Caption.Trim();
        CounterText = string.Format(
            CultureInfo.CurrentCulture,
            AppResources.GalleryViewerCounterFormat,
            _currentIndex + 1,
            _photos.Count);
        HasMultiplePhotos = _photos.Count > 1;
        CanGoPrevious = _currentIndex > 0;
        CanGoNext = _currentIndex < _photos.Count - 1;
        StartViewTracking(current.Photo.Id);
    }

    private void StartViewTracking(Guid photoId)
    {
        if (_photoViewTracker is null || photoId == Guid.Empty)
        {
            return;
        }

        var cts = new CancellationTokenSource();
        _viewTracking = cts;
        _ = TrackViewAfterDelayAsync(photoId, cts);
    }

    private async Task TrackViewAfterDelayAsync(Guid photoId, CancellationTokenSource cts)
    {
        try
        {
            await Task.Delay(PhotoViewTracker.MinimumViewDuration, _timeProvider, cts.Token).ConfigureAwait(false);
            if (!cts.IsCancellationRequested)
            {
                await _photoViewTracker!.RecordGalleryViewAsync(photoId, PhotoViewTracker.MinimumViewDuration, cts.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // User swiped away or left the viewer before the minimum duration elapsed.
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Tracking gallery view for photo {PhotoId} failed", photoId);
        }
    }
}
