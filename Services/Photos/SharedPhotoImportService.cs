using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Photos;

/// <summary>Default <see cref="ISharedPhotoImportService"/> over <see cref="IPickedPhotoStore"/> and the caregiver session.</summary>
public sealed class SharedPhotoImportService : ISharedPhotoImportService
{
    private readonly IPickedPhotoStore _store;
    private readonly IAdminSessionService _adminSession;
    private readonly ILogger<SharedPhotoImportService> _logger;
    private readonly object _gate = new();
    private IReadOnlyList<PickedPhotoFile>? _waiting;

    /// <summary>
    /// Initializes a new instance of the <see cref="SharedPhotoImportService"/> class.
    /// </summary>
    public SharedPhotoImportService(IPickedPhotoStore store, IAdminSessionService adminSession, ILogger<SharedPhotoImportService> logger)
    {
        _store = store;
        _adminSession = adminSession;
        _logger = logger;
        _adminSession.StateChanged += OnAdminStateChanged;
    }

    /// <inheritdoc />
    public event EventHandler<PhotoImportResult>? DeferredImportCompleted;

    /// <inheritdoc />
    public async Task<SharedPhotoOffer> OfferAsync(IReadOnlyList<PickedPhotoFile> files, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(files);
        if (files.Count == 0)
        {
            return new SharedPhotoOffer(SharedPhotoStatus.NothingShared, null);
        }

        if (!_adminSession.IsAdminUnlocked)
        {
            lock (_gate)
            {
                _waiting = files;
            }

            _logger.LogInformation("{Count} shared photos wait for the caregiver tier", files.Count);
            return new SharedPhotoOffer(SharedPhotoStatus.WaitingForCaregiver, null);
        }

        return new SharedPhotoOffer(SharedPhotoStatus.Imported, await ImportAsync(files, cancellationToken).ConfigureAwait(false));
    }

    /// <inheritdoc />
    public void DiscardWaiting()
    {
        lock (_gate)
        {
            _waiting = null;
        }
    }

    private async void OnAdminStateChanged(object? sender, EventArgs e)
    {
        IReadOnlyList<PickedPhotoFile>? files;
        lock (_gate)
        {
            files = _waiting;
            _waiting = null;
        }

        if (files is null || !_adminSession.IsAdminUnlocked)
        {
            return;
        }

        var result = await ImportAsync(files, CancellationToken.None).ConfigureAwait(false);
        DeferredImportCompleted?.Invoke(this, result);
    }

    private async Task<PhotoImportResult> ImportAsync(IReadOnlyList<PickedPhotoFile> files, CancellationToken cancellationToken)
    {
        try
        {
            return await _store.ImportAsync(files, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Importing shared photos failed");
            return new PhotoImportResult(0, 0, files.Count);
        }
    }
}
