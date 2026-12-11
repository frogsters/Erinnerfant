namespace Erinnerfant.Services.Security;

/// <summary>
/// Creates and checks salted one-way hashes of PINs, so PINs are never stored in plain text.
/// </summary>
public interface IPinHasher
{
    /// <summary>Hashes <paramref name="pin"/> with a new random salt.</summary>
    /// <returns>Self-describing hash including algorithm, work factor and salt.</returns>
    /// <exception cref="ArgumentException"><paramref name="pin"/> violates <see cref="PinPolicy"/>.</exception>
    string Hash(string pin);

    /// <summary>
    /// Checks <paramref name="pin"/> against <paramref name="storedHash"/> in constant time.
    /// Malformed PINs or hashes are reported as a mismatch.
    /// </summary>
    bool Verify(string pin, string storedHash);
}
