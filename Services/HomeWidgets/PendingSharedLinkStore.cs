namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Thread-safe in-memory <see cref="IPendingSharedLinkStore"/> (issue #161).
/// </summary>
public sealed class PendingSharedLinkStore : IPendingSharedLinkStore
{
    private readonly object _gate = new();
    private PendingExternalShare? _externalShare;
    private PendingShortcutDraft? _draft;

    /// <inheritdoc />
    public event EventHandler? ExternalSharePendingChanged;

    /// <inheritdoc />
    public bool HasPendingExternalShare
    {
        get
        {
            lock (_gate)
            {
                return _externalShare is not null;
            }
        }
    }

    /// <inheritdoc />
    public void SetExternalShare(string? rawText, string? subject)
    {
        lock (_gate)
        {
            _externalShare = new PendingExternalShare(rawText, subject);
        }

        ExternalSharePendingChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public bool TryTakeExternalShare(out PendingExternalShare? share)
    {
        lock (_gate)
        {
            share = _externalShare;
            _externalShare = null;
            return share is not null;
        }
    }

    /// <inheritdoc />
    public void SetDraft(PendingShortcutDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        lock (_gate)
        {
            _draft = draft;
        }
    }

    /// <inheritdoc />
    public bool TryTakeDraft(out PendingShortcutDraft? draft)
    {
        lock (_gate)
        {
            draft = _draft;
            _draft = null;
            return draft is not null;
        }
    }

    /// <inheritdoc />
    public void ClearDraft()
    {
        lock (_gate)
        {
            _draft = null;
        }
    }
}
