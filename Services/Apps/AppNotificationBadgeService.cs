using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Apps;

/// <summary>
/// Default <see cref="IAppNotificationBadgeService"/>: counts the notifications of <see cref="IActiveNotificationSource"/>
/// by <see cref="AppNotificationBadges.Count"/> whenever they change.
/// </summary>
public sealed class AppNotificationBadgeService : IAppNotificationBadgeService
{
    private readonly IActiveNotificationSource _source;
    private readonly ILogger<AppNotificationBadgeService> _logger;
    private readonly object _gate = new();
    private IReadOnlyDictionary<string, int> _counts = new Dictionary<string, int>(StringComparer.Ordinal);

    /// <summary>
    /// Initializes a new instance of the <see cref="AppNotificationBadgeService"/> class.
    /// </summary>
    public AppNotificationBadgeService(IActiveNotificationSource source, ILogger<AppNotificationBadgeService> logger)
    {
        _source = source;
        _logger = logger;

        // Both are singletons, so the subscription does not outlive the service.
        _source.Changed += (_, _) => Refresh();
        Refresh();
    }

    /// <inheritdoc />
    public event EventHandler? BadgesChanged;

    /// <inheritdoc />
    public bool IsSupported => _source.IsSupported;

    /// <inheritdoc />
    public bool HasAccess => _source.HasAccess;

    /// <inheritdoc />
    public IReadOnlyDictionary<string, int> Counts
    {
        get
        {
            lock (_gate)
            {
                return _counts;
            }
        }
    }

    /// <inheritdoc />
    public void OpenAccessSettings() => _source.OpenAccessSettings();

    private void Refresh()
    {
        try
        {
            var counts = _source.IsConnected
                ? AppNotificationBadges.Count(_source.Notifications)
                : new Dictionary<string, int>(StringComparer.Ordinal);
            lock (_gate)
            {
                if (AppNotificationBadges.AreEqual(_counts, counts))
                {
                    return;
                }

                _counts = counts;
            }

            _logger.LogDebug("Notification badges changed: {Count} apps with news", counts.Count);
            BadgesChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            // Raised from the notification listener: a failure here must never crash the process.
            _logger.LogError(ex, "Counting the notification badges failed");
        }
    }
}
