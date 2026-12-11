namespace Erinnerfant.Services.Security;

/// <summary>Outcome category of a PIN check.</summary>
public enum PinVerificationStatus
{
    /// <summary>The PIN matched.</summary>
    Success,

    /// <summary>The PIN is well-formed but wrong.</summary>
    WrongPin,

    /// <summary>The input is not a four-digit PIN.</summary>
    InvalidFormat,

    /// <summary>No PIN of this kind has been set up yet.</summary>
    NotConfigured,

    /// <summary>Too many wrong attempts; checks are refused until <see cref="PinVerificationResult.RetryAfter"/> has passed.</summary>
    LockedOut
}

/// <summary>
/// Result of checking a PIN.
/// </summary>
/// <param name="Status">Outcome of the check.</param>
/// <param name="RemainingAttempts">Wrong attempts left before a lockout; only meaningful for <see cref="PinVerificationStatus.WrongPin"/>.</param>
/// <param name="RetryAfter">Remaining lockout time; only meaningful for <see cref="PinVerificationStatus.LockedOut"/>.</param>
public readonly record struct PinVerificationResult(
    PinVerificationStatus Status,
    int RemainingAttempts = 0,
    TimeSpan RetryAfter = default)
{
    /// <summary>Gets a value indicating whether the PIN matched.</summary>
    public bool Succeeded => Status == PinVerificationStatus.Success;
}
