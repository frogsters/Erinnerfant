using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models.Galleries;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Galleries;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin view model listing curated memory galleries with creation, reordering, editing and deletion (issue #128).
/// </summary>
public sealed partial class GalleryManagementViewModel : AdminViewModelBase
{
    private readonly IPhotoGalleryService _galleries;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;

    [ObservableProperty]
    private bool hasNoGalleries = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="GalleryManagementViewModel"/> class.
    /// </summary>
    public GalleryManagementViewModel(
        IPhotoGalleryService galleries,
        INavigationService navigation,
        IDialogService dialogs,
        IAdminSessionService adminSession,
        ILogger<GalleryManagementViewModel> logger)
        : base(adminSession, logger)
    {
        _galleries = galleries;
        _navigation = navigation;
        _dialogs = dialogs;
    }

    /// <summary>Gets all curated galleries in display order.</summary>
    public ObservableCollection<GalleryManagementItemViewModel> Galleries { get; } = [];

    /// <summary>Loads all galleries from storage; called whenever the page appears.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(ReloadInternalAsync);

    /// <summary>Prompts for a gallery title, creates the gallery and opens its editor.</summary>
    [RelayCommand]
    private Task CreateGalleryAsync() => RunAdminAsync(async () =>
    {
        var title = await _dialogs.PromptAsync(
            AppResources.GalleryManagementCreateTitle,
            AppResources.GalleryManagementCreateMessage,
            AppResources.GalleryManagementCreateAccept,
            AppResources.CommonCancel);
        if (string.IsNullOrWhiteSpace(title))
        {
            return;
        }

        var created = await _galleries.CreateGalleryAsync(title);
        await ReloadInternalAsync();
        await _navigation.PushAsync(Routes.GalleryEdit, GalleryNavigation.CreateParameters(created.Id));
    });

    private async Task ReloadInternalAsync()
    {
        var summaries = await _galleries.GetGalleriesAsync();
        Galleries.Clear();
        for (var i = 0; i < summaries.Count; i++)
        {
            var summary = summaries[i];
            Galleries.Add(new GalleryManagementItemViewModel(
                summary,
                canMoveUp: i > 0,
                canMoveDown: i < summaries.Count - 1,
                edit: OpenEditAsync,
                move: MoveAsync,
                delete: DeleteAsync));
        }

        HasNoGalleries = Galleries.Count == 0;
    }

    private Task OpenEditAsync(Guid galleryId) => RunAdminAsync(() =>
        _navigation.PushAsync(Routes.GalleryEdit, GalleryNavigation.CreateParameters(galleryId)));

    private Task MoveAsync(Guid galleryId, int offset) => RunAdminAsync(async () =>
    {
        await _galleries.MoveGalleryAsync(galleryId, offset);
        await ReloadInternalAsync();
    });

    private Task DeleteAsync(GallerySummary summary) => RunAdminAsync(async () =>
    {
        var confirmed = await _dialogs.ConfirmAsync(
            AppResources.GalleryManagementDeleteTitle,
            string.Format(CultureInfo.CurrentCulture, AppResources.GalleryManagementDeleteMessageFormat, summary.Gallery.Title),
            AppResources.GalleryManagementDeleteAccept,
            AppResources.CommonCancel);
        if (!confirmed)
        {
            return;
        }

        await _galleries.DeleteGalleryAsync(summary.Gallery.Id);
        await ReloadInternalAsync();
    });
}

/// <summary>One row in <see cref="GalleryManagementViewModel"/> representing a curated gallery (issue #128).</summary>
public sealed partial class GalleryManagementItemViewModel
{
    private readonly GallerySummary _summary;
    private readonly Func<Guid, Task> _edit;
    private readonly Func<Guid, int, Task> _move;
    private readonly Func<GallerySummary, Task> _delete;

    /// <summary>
    /// Initializes a new instance of the <see cref="GalleryManagementItemViewModel"/> class.
    /// </summary>
    public GalleryManagementItemViewModel(
        GallerySummary summary,
        bool canMoveUp,
        bool canMoveDown,
        Func<Guid, Task> edit,
        Func<Guid, int, Task> move,
        Func<GallerySummary, Task> delete)
    {
        _summary = summary;
        CanMoveUp = canMoveUp;
        CanMoveDown = canMoveDown;
        _edit = edit;
        _move = move;
        _delete = delete;

        var badges = new List<string>();
        if (summary.Gallery.IsEnabledForGames)
        {
            badges.Add(AppResources.GalleryManagementBadgeGames);
        }

        if (summary.Gallery.ShowInDashboardWidget)
        {
            badges.Add(AppResources.GalleryManagementBadgeWidget);
        }

        BadgesText = string.Join(" · ", badges);
    }

    /// <summary>Gets the gallery identifier.</summary>
    public Guid Id => _summary.Gallery.Id;

    /// <summary>Gets the gallery title.</summary>
    public string Title => _summary.Gallery.Title;

    /// <summary>Gets the cover file path, if any.</summary>
    public string? CoverFilePath => _summary.CoverFilePath;

    /// <summary>Gets a value indicating whether the gallery has a cover image.</summary>
    public bool HasCover => !string.IsNullOrEmpty(CoverFilePath);

    /// <summary>Gets a value indicating whether the gallery has no cover image yet.</summary>
    public bool HasNoCover => !HasCover;

    /// <summary>Gets the formatted photo count text.</summary>
    public string PhotoCountText => FormatPhotoCount(_summary.PhotoCount);

    /// <summary>Gets the active feature badges joined by a middle dot.</summary>
    public string BadgesText { get; }

    /// <summary>Gets a value indicating whether at least one badge is shown.</summary>
    public bool HasBadges => !string.IsNullOrEmpty(BadgesText);

    /// <summary>Gets a value indicating whether this gallery can move up.</summary>
    public bool CanMoveUp { get; }

    /// <summary>Gets a value indicating whether this gallery can move down.</summary>
    public bool CanMoveDown { get; }

    /// <summary>Formats a gallery photo count in natural German.</summary>
    public static string FormatPhotoCount(int count) => count switch
    {
        <= 0 => AppResources.GalleriesPhotoCountZero,
        1 => AppResources.GalleriesPhotoCountSingle,
        _ => string.Format(CultureInfo.CurrentCulture, AppResources.GalleriesPhotoCountFormat, count)
    };

    [RelayCommand]
    private Task EditAsync() => _edit(Id);

    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private Task MoveUpAsync() => _move(Id, -1);

    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private Task MoveDownAsync() => _move(Id, 1);

    [RelayCommand]
    private Task DeleteAsync() => _delete(_summary);
}
