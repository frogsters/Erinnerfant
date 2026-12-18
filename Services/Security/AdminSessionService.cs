using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Security;

/// <summary>
/// In-memory <see cref="IAdminSessionService"/> backed by the admin PIN of <see cref="ISecurityService"/>. The session
/// stays unlocked until the caregiver ends it or nobody touches the app for <see cref="InactivityTimeout"/>. Closing or
/// backgrounding the app does not lock it; the inactivity time keeps running in the background (issue #157).
/// </summary>
public sealed class AdminSessionService : IAdminSessionService, IDisposable
{
    /// <summary>Time without any interaction after which the admin tier locks itself (issues #109, #157).</summary>
    public static readonly TimeSpan InactivityTimeout = TimeSpan.FromMinutes(3);

    private readonly ISecurityService _security;
    private readonly IUserActivityMonitor _activity;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AdminSessionService> _logger;
    private readonly object _gate = new();
    private volatile bool _isAdminUnlocked;
    private ITimer? _inactivityTimer;

    /// <summary>
    /// Initializes a new instance of the <see cref="AdminSessionService"/> class.
    /// </summary>
    public AdminSessionService(
        ISecurityService security,
        IUserActivityMonitor activity,
        TimeProvider timeProvider,
        ILogger<AdminSessionService> logger)
    {
        _security = security;
        _activity = activity;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? StateChanged;

    /// <inheritdoc />
    public bool IsAdminUnlocked => _isAdminUnlocked;

    /// <inheritdoc />
    public Task<bool> IsAdminPinConfiguredAsync() => _security.HasPinAsync(PinKind.Admin);

    /// <inheritdoc />
    public async Task<PinVerificationResult> UnlockAsync(string adminPin)
    {
        var result = await _security.VerifyPinAsync(PinKind.Admin, adminPin).ConfigureAwait(false);
        if (result.Succeeded)
        {
            SetUnlocked(true);
            _logger.LogInformation("Admin tier unlocked");
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<PinChangeResult> CreateAdminPinAndUnlockAsync(string adminPin)
    {
        if (await _security.HasPinAsync(PinKind.Admin).ConfigureAwait(false))
        {
            throw new InvalidOperationException("An admin PIN already exists.");
        }

        var result = await _security.SetPinAsync(PinKind.Admin, adminPin).ConfigureAwait(false);
        if (result == PinChangeResult.Saved)
        {
            SetUnlocked(true);
            _logger.LogInformation("First admin PIN created; admin tier unlocked");
        }

        return result;
    }

    /// <inheritdoc />
    public void Lock(AdminLockReason reason)
    {
        if (SetUnlocked(false))
        {
            _logger.LogInformation("Admin tier locked ({Reason})", reason);
        }
    }

    /// <inheritdoc />
    public void CheckInactivity()
    {
        if (_isAdminUnlocked && IdleTime() >= InactivityTimeout)
        {
            Lock(AdminLockReason.Inactive);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            _inactivityTimer?.Dispose();
            _inactivityTimer = null;
        }
    }

    /// <returns><c>true</c> if the state changed.</returns>
    private bool SetUnlocked(bool unlocked)
    {
        lock (_gate)
        {
            if (_isAdminUnlocked == unlocked)
            {
                return false;
            }

            _isAdminUnlocked = unlocked;
            _inactivityTimer?.Dispose();
            _inactivityTimer = null;
            if (unlocked)
            {
                // Entering the PIN is the first interaction of the session.
                _activity.ReportActivity();
                _inactivityTimer = _timeProvider.CreateTimer(_ => OnInactivityCheck(), null, InactivityTimeout, Timeout.InfiniteTimeSpan);
            }
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private TimeSpan IdleTime() => _timeProvider.GetUtcNow() - _activity.LastActivity;

    /// <summary>
    /// Locks once the last interaction is <see cref="InactivityTimeout"/> ago; otherwise checks again when it would be.
    /// Touches only update a timestamp, so the timer is not restarted for every one of them.
    /// </summary>
    private void OnInactivityCheck()
    {
        try
        {
            var idle = IdleTime();
            if (idle >= InactivityTimeout)
            {
                Lock(AdminLockReason.Inactive);
                return;
            }

            lock (_gate)
            {
                _inactivityTimer?.Change(InactivityTimeout - idle, Timeout.InfiniteTimeSpan);
            }
        }
        catch (Exception ex)
        {
            // A timer callback must never crash the app; locking is the safe outcome.
            _logger.LogError(ex, "Checking the caregiver mode for inactivity failed");
            Lock(AdminLockReason.Inactive);
        }
    }
}
