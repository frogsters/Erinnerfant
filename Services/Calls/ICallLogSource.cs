using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Platform source of the device call log (issue #132).
/// </summary>
/// <remarks>
/// Google Play policy allows reading the device call log only while the app holds the default phone app role
/// (<c>ROLE_DIALER</c>). Every implementation must check that role before every query and return empty when it is not held.
/// </remarks>
public interface ICallLogSource
{
    /// <summary>Gets a value indicating whether the platform supports reading the device call log.</summary>
    bool IsSupported { get; }

    /// <summary>Gets a value indicating whether the runtime permission <c>READ_CALL_LOG</c> is granted.</summary>
    bool IsPermissionGranted { get; }

    /// <summary>
    /// Gets a value indicating whether the device call log may be read right now, i.e. the app holds <c>ROLE_DIALER</c>
    /// and <c>READ_CALL_LOG</c> is granted.
    /// </summary>
    bool HasAccess { get; }

    /// <summary>
    /// Requests the <c>READ_CALL_LOG</c> runtime permission. Never throws. Does not show the system dialog and returns
    /// <c>false</c> while the app is not the default phone app (<c>ROLE_DIALER</c>), as required by Google Play policy.
    /// </summary>
    /// <returns><c>true</c> if the permission is granted afterwards.</returns>
    Task<bool> RequestPermissionAsync();

    /// <summary>
    /// Reads up to <paramref name="maxCount"/> entries from the device call log, newest first.
    /// Checks <c>ROLE_DIALER</c> and <c>READ_CALL_LOG</c> before every access and returns empty if either is missing.
    /// </summary>
    /// <param name="maxCount">Maximum number of entries to return.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The entries, newest first, or empty if access is not allowed.</returns>
    Task<IReadOnlyList<CallLogEntry>> ReadRecentCallsAsync(int maxCount, CancellationToken cancellationToken = default);
}

/// <summary><see cref="ICallLogSource"/> of platforms without a device call log (e.g. iOS).</summary>
public sealed class UnsupportedCallLogSource : ICallLogSource
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public bool IsPermissionGranted => false;

    /// <inheritdoc />
    public bool HasAccess => false;

    /// <inheritdoc />
    public Task<bool> RequestPermissionAsync() => Task.FromResult(false);

    /// <inheritdoc />
    public Task<IReadOnlyList<CallLogEntry>> ReadRecentCallsAsync(int maxCount, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CallLogEntry>>(Array.Empty<CallLogEntry>());
}
