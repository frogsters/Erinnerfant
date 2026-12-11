using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Security;

/// <summary>
/// In-memory <see cref="IAdminSessionService"/> backed by the admin PIN of <see cref="ISecurityService"/>.
/// </summary>
public sealed class AdminSessionService : IAdminSessionService
{
    private readonly ISecurityService _security;
    private readonly ILogger<AdminSessionService> _logger;
    private volatile bool _isAdminUnlocked;

    /// <summary>
    /// Initializes a new instance of the <see cref="AdminSessionService"/> class.
    /// </summary>
    public AdminSessionService(ISecurityService security, ILogger<AdminSessionService> logger)
    {
        _security = security;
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
        if (!_isAdminUnlocked)
        {
            return;
        }

        SetUnlocked(false);
        _logger.LogInformation("Admin tier locked ({Reason})", reason);
    }

    private void SetUnlocked(bool unlocked)
    {
        if (_isAdminUnlocked == unlocked)
        {
            return;
        }

        _isAdminUnlocked = unlocked;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
