namespace Erinnerfant.Services.Apps;

/// <summary>
/// The live numbers of the notification badges on the app tiles of the start page and the app drawer (issue #65). The counts
/// are kept only in memory: notifications arrive and are swiped away outside Erinnerfant, so a stored counter would be wrong.
/// Without the notification access every count is 0.
/// </summary>
public interface IAppNotificationBadgeService
{
    /// <summary>Gets a value indicating whether the platform can show badges at all.</summary>
    bool IsSupported { get; }

    /// <summary>Gets a value indicating whether the notification access is granted.</summary>
    bool HasAccess { get; }

    /// <summary>Gets the number of new notifications per package name; apps without news are missing.</summary>
    IReadOnlyDictionary<string, int> Counts { get; }

    /// <summary>Raised on any thread after <see cref="Counts"/> changed.</summary>
    event EventHandler? BadgesChanged;

    /// <summary>Opens the system setting where the notification access is granted.</summary>
    void OpenAccessSettings();
}
