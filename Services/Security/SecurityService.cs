using System.Globalization;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Security;

/// <summary>
/// Default <see cref="ISecurityService"/> based on <see cref="IPinHasher"/> and <see cref="ISecureKeyValueStore"/>.
/// </summary>
public sealed class SecurityService : ISecurityService
{
    /// <summary>Wrong attempts allowed per PIN before checks are refused for <see cref="LockoutDuration"/>.</summary>
    public const int MaxFailedAttempts = PinPolicy.MaxFailedAttempts;

    /// <summary>Time for which PIN checks are refused after <see cref="MaxFailedAttempts"/> wrong attempts.</summary>
    public static readonly TimeSpan LockoutDuration = PinPolicy.LockoutDuration;

    private const string BiometricUnlockKey = "security.user.biometricUnlock";
    private const string EnabledValue = "true";

    private readonly IPinHasher _hasher;
    private readonly ISecureKeyValueStore _store;
    private readonly IBiometricAuthService _biometrics;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<SecurityService> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="SecurityService"/> class.
    /// </summary>
    public SecurityService(
        IPinHasher hasher,
        ISecureKeyValueStore store,
        IBiometricAuthService biometrics,
        TimeProvider timeProvider,
        ILogger<SecurityService> logger)
    {
        _hasher = hasher;
        _store = store;
        _biometrics = biometrics;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    private DateTimeOffset UtcNow => _timeProvider.GetUtcNow();

    /// <inheritdoc />
    public async Task<bool> HasPinAsync(PinKind kind) =>
        !string.IsNullOrEmpty(await _store.GetAsync(HashKey(kind)).ConfigureAwait(false));

    /// <inheritdoc />
    public async Task<PinChangeResult> SetPinAsync(PinKind kind, string pin)
    {
        if (!PinPolicy.IsWellFormed(pin))
        {
            return PinChangeResult.InvalidFormat;
        }

        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var otherHash = await _store.GetAsync(HashKey(Other(kind))).ConfigureAwait(false);
            if (otherHash is not null && await Task.Run(() => _hasher.Verify(pin, otherHash)).ConfigureAwait(false))
            {
                return PinChangeResult.SameAsOtherPin;
            }

            var hash = await Task.Run(() => _hasher.Hash(pin)).ConfigureAwait(false);
            await _store.SetAsync(HashKey(kind), hash).ConfigureAwait(false);
            await ResetFailuresAsync(kind).ConfigureAwait(false);
            _logger.LogInformation("{Kind} PIN set", kind);
            return PinChangeResult.Saved;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task RemoveUserPinAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            await _store.RemoveAsync(BiometricUnlockKey).ConfigureAwait(false);
            await _store.RemoveAsync(HashKey(PinKind.User)).ConfigureAwait(false);
            await ResetFailuresAsync(PinKind.User).ConfigureAwait(false);
            _logger.LogInformation("User PIN and biometric unlock removed");
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<PinVerificationResult> VerifyPinAsync(PinKind kind, string pin)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var lockedUntil = await GetLockedUntilAsync(kind).ConfigureAwait(false);
            if (lockedUntil > UtcNow)
            {
                return new PinVerificationResult(PinVerificationStatus.LockedOut, RetryAfter: lockedUntil.Value - UtcNow);
            }

            var storedHash = await _store.GetAsync(HashKey(kind)).ConfigureAwait(false);
            if (string.IsNullOrEmpty(storedHash))
            {
                return new PinVerificationResult(PinVerificationStatus.NotConfigured);
            }

            if (!PinPolicy.IsWellFormed(pin))
            {
                return new PinVerificationResult(PinVerificationStatus.InvalidFormat);
            }

            if (await Task.Run(() => _hasher.Verify(pin, storedHash)).ConfigureAwait(false))
            {
                await ResetFailuresAsync(kind).ConfigureAwait(false);
                return new PinVerificationResult(PinVerificationStatus.Success);
            }

            return await RegisterFailureAsync(kind).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<TimeSpan> GetLockoutRemainingAsync(PinKind kind)
    {
        var lockedUntil = await GetLockedUntilAsync(kind).ConfigureAwait(false);
        var remaining = lockedUntil - UtcNow;
        return remaining > TimeSpan.Zero ? remaining.Value : TimeSpan.Zero;
    }

    /// <inheritdoc />
    public async Task<bool> IsBiometricUnlockEnabledAsync() =>
        await _store.GetAsync(BiometricUnlockKey).ConfigureAwait(false) == EnabledValue
        && await HasPinAsync(PinKind.User).ConfigureAwait(false);

    /// <inheritdoc />
    public async Task<BiometricSetupResult> SetBiometricUnlockEnabledAsync(bool enabled)
    {
        if (!enabled)
        {
            await _store.RemoveAsync(BiometricUnlockKey).ConfigureAwait(false);
            _logger.LogInformation("Biometric unlock disabled");
            return BiometricSetupResult.Disabled;
        }

        if (!await HasPinAsync(PinKind.User).ConfigureAwait(false))
        {
            return BiometricSetupResult.UserPinRequired;
        }

        if (await _biometrics.GetAvailabilityAsync().ConfigureAwait(false) != BiometricAvailability.Available)
        {
            return BiometricSetupResult.Unavailable;
        }

        var confirmation = await _biometrics.AuthenticateAsync().ConfigureAwait(false);
        if (confirmation != BiometricAuthResult.Succeeded)
        {
            _logger.LogInformation("Biometric unlock not enabled: confirmation {Result}", confirmation);
            return BiometricSetupResult.NotConfirmed;
        }

        await _store.SetAsync(BiometricUnlockKey, EnabledValue).ConfigureAwait(false);
        _logger.LogInformation("Biometric unlock enabled");
        return BiometricSetupResult.Enabled;
    }

    private static PinKind Other(PinKind kind) => kind == PinKind.Admin ? PinKind.User : PinKind.Admin;

    private static string HashKey(PinKind kind) => $"security.{KeyPrefix(kind)}.pinHash";

    private static string FailuresKey(PinKind kind) => $"security.{KeyPrefix(kind)}.failedAttempts";

    private static string LockedUntilKey(PinKind kind) => $"security.{KeyPrefix(kind)}.lockedUntil";

    private static string KeyPrefix(PinKind kind) => kind == PinKind.Admin ? "admin" : "user";

    private async Task<PinVerificationResult> RegisterFailureAsync(PinKind kind)
    {
        var stored = await _store.GetAsync(FailuresKey(kind)).ConfigureAwait(false);
        var failures = int.TryParse(stored, NumberStyles.None, CultureInfo.InvariantCulture, out var count) ? count + 1 : 1;

        if (failures >= MaxFailedAttempts)
        {
            var lockedUntil = UtcNow + LockoutDuration;
            await _store.SetAsync(LockedUntilKey(kind), lockedUntil.UtcTicks.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
            await _store.RemoveAsync(FailuresKey(kind)).ConfigureAwait(false);
            _logger.LogWarning("{Kind} PIN locked for {Duration} after {Attempts} wrong attempts", kind, LockoutDuration, failures);
            return new PinVerificationResult(PinVerificationStatus.LockedOut, RetryAfter: LockoutDuration);
        }

        await _store.SetAsync(FailuresKey(kind), failures.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
        _logger.LogInformation("Wrong {Kind} PIN ({Attempts} of {Max})", kind, failures, MaxFailedAttempts);
        return new PinVerificationResult(PinVerificationStatus.WrongPin, RemainingAttempts: MaxFailedAttempts - failures);
    }

    private async Task<DateTimeOffset?> GetLockedUntilAsync(PinKind kind)
    {
        var stored = await _store.GetAsync(LockedUntilKey(kind)).ConfigureAwait(false);
        return long.TryParse(stored, NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)
            && ticks >= DateTimeOffset.MinValue.UtcTicks && ticks <= DateTimeOffset.MaxValue.UtcTicks
            ? new DateTimeOffset(ticks, TimeSpan.Zero)
            : null;
    }

    private async Task ResetFailuresAsync(PinKind kind)
    {
        await _store.RemoveAsync(FailuresKey(kind)).ConfigureAwait(false);
        await _store.RemoveAsync(LockedUntilKey(kind)).ConfigureAwait(false);
    }
}
