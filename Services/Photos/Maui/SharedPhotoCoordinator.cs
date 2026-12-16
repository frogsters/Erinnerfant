using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Security;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Photos.Maui;

/// <summary>
/// Shows the caregiver prompt and the confirmation for photos shared with Erinnerfant (issue #105).
/// </summary>
public sealed class SharedPhotoCoordinator
{
    private readonly ISharedPhotoImportService _imports;
    private readonly IAdminSessionService _adminSession;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly ILogger<SharedPhotoCoordinator> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SharedPhotoCoordinator"/> class.
    /// </summary>
    public SharedPhotoCoordinator(
        ISharedPhotoImportService imports,
        IAdminSessionService adminSession,
        INavigationService navigation,
        IDialogService dialogs,
        ILogger<SharedPhotoCoordinator> logger)
    {
        _imports = imports;
        _adminSession = adminSession;
        _navigation = navigation;
        _dialogs = dialogs;
        _logger = logger;
        _imports.DeferredImportCompleted += (_, result) => MainThread.BeginInvokeOnMainThread(() => _ = ShowAsync(SharedPhotoMessages.ForImport(result)));
    }

    /// <summary>Handles photos shared with the app: imports them or asks for the caregiver PIN first.</summary>
    public async Task HandleAsync(IReadOnlyList<PickedPhotoFile> files)
    {
        try
        {
            var offer = await _imports.OfferAsync(files);
            switch (offer.Status)
            {
                case SharedPhotoStatus.Imported when offer.Import is { } import:
                    await ShowAsync(SharedPhotoMessages.ForImport(import));
                    break;
                case SharedPhotoStatus.WaitingForCaregiver:
                    await ShowAsync(AppResources.SharedPhotosCaregiverNeeded);
                    await _navigation.PushAsync(Routes.PinEntry, PinEntryViewModel.CreateParameters(PinEntryMode.UnlockAdmin, Routes.Settings));
                    break;
                case SharedPhotoStatus.NothingShared:
                    await ShowAsync(AppResources.SharedPhotosNoneAdded);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Handling shared photos failed");
        }
    }

    /// <summary>Drops shared photos that still wait for the caregiver tier, e.g. when the app goes to the background.</summary>
    public void DiscardWaiting() => _imports.DiscardWaiting();

    private async Task ShowAsync(string message)
    {
        try
        {
            await _dialogs.AlertAsync(AppResources.SharedPhotosTitle, message, AppResources.CommonClose);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Showing the shared photo confirmation failed");
        }
    }
}
