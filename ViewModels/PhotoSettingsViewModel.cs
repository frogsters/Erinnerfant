using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Models.Photos;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Galleries;
using Erinnerfant.Services.Photos;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the photo settings (issue #34): the size of the photo pool and the own photos picked with the system
/// photo picker. The page belongs to the admin tier.
/// </summary>
public partial class PhotoSettingsViewModel : AdminViewModelBase
{
    private readonly ISettingsService _settings;
    private readonly IPickedPhotoStore _store;
    private readonly IPhotoPicker _picker;
    private readonly IDialogService _dialogs;
    private readonly IPhotoGalleryService? _galleries;
    private readonly INavigationService? _navigation;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PickedCountText), nameof(HasPickedPhotos))]
    private int pickedCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusMessage))]
    private string? statusMessage;

    [ObservableProperty]
    private string galleriesSummaryText = AppResources.PhotoSettingsGalleriesEmptySummary;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhotoSettingsViewModel"/> class.
    /// </summary>
    public PhotoSettingsViewModel(
        ISettingsService settings,
        IPickedPhotoStore store,
        IPhotoPicker picker,
        IDialogService dialogs,
        IAdminSessionService adminSession,
        ILogger<PhotoSettingsViewModel> logger,
        IPhotoGalleryService? galleries = null,
        INavigationService? navigation = null)
        : base(adminSession, logger)
    {
        _settings = settings;
        _store = store;
        _picker = picker;
        _dialogs = dialogs;
        _galleries = galleries;
        _navigation = navigation;
        PoolSizeGroup = new(
            AppResources.PhotoSettingsPoolSizeTitle,
            settings.Current.PhotoPoolSize,
            PhotoPoolSize.Presets.Select(size => new Choice(PoolSizeTitle(size), size, ShortTitle: PoolSizeShortTitle(size))),
            value => Save(s => s with { PhotoPoolSize = (int)value }),
            AppResources.PhotoSettingsPoolSizeHint,
            preferSegmentedRow: true);
    }

    /// <summary>Gets the choice how many own photos the pool includes.</summary>
    public ChoiceGroupViewModel PoolSizeGroup { get; }

    /// <summary>Gets how many own photos are picked into the app, as a sentence.</summary>
    public string PickedCountText => string.Format(CultureInfo.CurrentCulture, AppResources.PhotoSettingsPickedCountFormat, PickedCount);

    /// <summary>Gets a value indicating whether own photos are picked into the app.</summary>
    public bool HasPickedPhotos => PickedCount > 0;

    /// <summary>Gets a value indicating whether <see cref="StatusMessage"/> is shown.</summary>
    public bool HasStatusMessage => !string.IsNullOrEmpty(StatusMessage);

    /// <summary>Reads the number of picked photos again; called whenever the page appears.</summary>
    [RelayCommand]
    private Task RefreshAsync() => RunSafeAsync(async () =>
    {
        PickedCount = (await _store.GetAllAsync()).Count;
        if (_galleries is not null)
        {
            var summaries = await _galleries.GetGalleriesAsync();
            var photoCount = summaries.Sum(s => s.PhotoCount);
            GalleriesSummaryText = summaries.Count switch
            {
                0 => AppResources.PhotoSettingsGalleriesEmptySummary,
                1 => string.Format(CultureInfo.CurrentCulture, AppResources.PhotoSettingsGalleriesSummarySingleFormat, photoCount),
                _ => string.Format(CultureInfo.CurrentCulture, AppResources.PhotoSettingsGalleriesSummaryFormat, summaries.Count, photoCount)
            };
        }
    });

    /// <summary>Opens the curated gallery management page (issue #128).</summary>
    [RelayCommand]
    private Task ManageGalleriesAsync() => RunAdminAsync(async () =>
    {
        if (_navigation is not null)
        {
            await _navigation.PushAsync(Routes.GalleryManagement);
        }
    });

    /// <summary>Opens the system photo picker and adds the chosen photos to the pool.</summary>
    [RelayCommand]
    private Task AddPhotosAsync() => RunAdminAsync(async () =>
    {
        StatusMessage = null;
        var files = await _picker.PickAsync();
        if (files.Count == 0)
        {
            return;
        }

        var result = await _store.ImportAsync(files);
        PickedCount = (await _store.GetAllAsync()).Count;
        StatusMessage = string.Format(CultureInfo.CurrentCulture, AppResources.PhotoSettingsImportResultFormat, result.Imported)
            + (result.SkippedScreenshots > 0 ? " " + string.Format(CultureInfo.CurrentCulture, AppResources.PhotoSettingsImportScreenshotsFormat, result.SkippedScreenshots) : string.Empty)
            + (result.Failed > 0 ? " " + string.Format(CultureInfo.CurrentCulture, AppResources.PhotoSettingsImportFailedFormat, result.Failed) : string.Empty);
    });

    /// <summary>Removes all picked photos from the app after a confirmation; the originals stay on the device.</summary>
    [RelayCommand]
    private Task ClearPhotosAsync() => RunAdminAsync(async () =>
    {
        var confirmed = await _dialogs.ConfirmAsync(
            AppResources.PhotoSettingsClearTitle,
            AppResources.PhotoSettingsClearMessage,
            AppResources.PhotoSettingsClearAccept,
            AppResources.CommonCancel);
        if (!confirmed)
        {
            return;
        }

        await _store.ClearAsync();
        PickedCount = 0;
        StatusMessage = null;
    });

    private static string PoolSizeTitle(int size) => size == PhotoPoolSize.All
        ? AppResources.PhotoSettingsPoolSizeAll
        : string.Format(CultureInfo.CurrentCulture, AppResources.PhotoSettingsPoolSizeFormat, size);

    private static string PoolSizeShortTitle(int size) => size == PhotoPoolSize.All
        ? AppResources.PhotoSettingsPoolSizeAll
        : string.Format(CultureInfo.CurrentCulture, AppResources.PhotoSettingsPoolSizeShortFormat, size);

    private void Save(Func<AppSettings, AppSettings> change)
    {
        if (!AdminSession.IsAdminUnlocked)
        {
            Logger.LogWarning("Saving the photo settings refused: admin tier is locked");
            return;
        }

        try
        {
            ErrorMessage = null;
            _settings.Save(change(_settings.Current));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Saving the photo settings failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }
}
