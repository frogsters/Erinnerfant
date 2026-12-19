using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Security;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Default <see cref="ISharedLinkCoordinator"/> enforcing caregiver PIN protection before saving
/// externally shared links to the start page (issue #161).
/// </summary>
public sealed class SharedLinkCoordinator : ISharedLinkCoordinator
{
    private readonly IPendingSharedLinkStore _store;
    private readonly IAdminSessionService _adminSession;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly ILogger<SharedLinkCoordinator> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SharedLinkCoordinator"/> class.
    /// </summary>
    public SharedLinkCoordinator(
        IPendingSharedLinkStore store,
        IAdminSessionService adminSession,
        INavigationService navigation,
        IDialogService dialogs,
        ILogger<SharedLinkCoordinator> logger)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _adminSession = adminSession ?? throw new ArgumentNullException(nameof(adminSession));
        _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task ProcessPendingExternalShareAsync()
    {
        if (!_store.TryTakeExternalShare(out var share) || share is null)
        {
            return;
        }

        try
        {
            var parsed = SharedLinkParser.Parse(share.RawText, share.Subject);
            if (!parsed.IsValid || parsed.Uri is null)
            {
                _logger.LogInformation(
                    "Ignored external text share without valid http/https URL (hasNonHttpScheme={HasNonHttpScheme})",
                    parsed.HasNonHttpScheme);

                var message = parsed.HasNonHttpScheme
                    ? AppResources.SharedLinkUnsupportedScheme
                    : AppResources.SharedLinkNoUrlFound;
                await _dialogs.AlertAsync(AppResources.SharedLinkTitle, message, AppResources.CommonClose);
                return;
            }

            _store.SetDraft(new PendingShortcutDraft(parsed.Uri, parsed.SuggestedTitle));

            var pinConfigured = await _adminSession.IsAdminPinConfiguredAsync();
            if (pinConfigured && !_adminSession.IsAdminUnlocked)
            {
                _logger.LogInformation("External shared link awaits caregiver PIN before opening save dialog");
                await _navigation.PushAsync(
                    Routes.PinEntry,
                    PinEntryViewModel.CreateParameters(PinEntryMode.UnlockAdmin, Routes.MainSaveWebShortcut));
                return;
            }

            await _navigation.PushAsync(Routes.SaveWebShortcut);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Handling an externally shared link failed");
        }
    }

    /// <inheritdoc />
    public async Task OpenSaveFlowAsync(Uri url, string? suggestedTitle)
    {
        ArgumentNullException.ThrowIfNull(url);

        try
        {
            var title = SharedLinkParser.SuggestTitle(suggestedTitle, url);
            _store.SetDraft(new PendingShortcutDraft(url, title));

            var pinConfigured = await _adminSession.IsAdminPinConfiguredAsync();
            if (pinConfigured && !_adminSession.IsAdminUnlocked)
            {
                await _navigation.PushAsync(
                    Routes.PinEntry,
                    PinEntryViewModel.CreateParameters(PinEntryMode.UnlockAdmin, Routes.MainSaveWebShortcut));
                return;
            }

            await _navigation.PushAsync(Routes.SaveWebShortcut);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Opening the save-shortcut flow for {Url} failed", url);
        }
    }
}
