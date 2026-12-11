using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Erinnerfant.Services.Security;

/// <summary>
/// <see cref="IPinHasher"/> based on PBKDF2 with HMAC-SHA256 and a 16-byte random salt.
/// </summary>
/// <remarks>
/// Hashes have the form <c>pbkdf2-sha256$iterations$salt$hash</c> (Base64), so the work factor can be
/// raised later without invalidating stored PINs. A four-digit PIN has only 10,000 combinations, so the
/// hash mainly prevents plain-text disclosure; brute force is limited by the encrypted secure storage
/// and the attempt lockout of the security service.
/// </remarks>
public sealed class Pbkdf2PinHasher : IPinHasher
{
    /// <summary>Default PBKDF2 iteration count, balanced for low-end phones.</summary>
    public const int DefaultIterations = 100_000;

    private const string Algorithm = "pbkdf2-sha256";
    private const char Separator = '$';
    private const int SaltSize = 16;
    private const int HashSize = 32;

    private readonly int _iterations;

    /// <summary>
    /// Initializes a new instance of the <see cref="Pbkdf2PinHasher"/> class with <see cref="DefaultIterations"/>.
    /// </summary>
    public Pbkdf2PinHasher()
        : this(DefaultIterations)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Pbkdf2PinHasher"/> class.
    /// </summary>
    /// <param name="iterations">PBKDF2 iteration count for new hashes.</param>
    public Pbkdf2PinHasher(int iterations)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(iterations, 1);
        _iterations = iterations;
    }

    /// <inheritdoc />
    public string Hash(string pin)
    {
        if (!PinPolicy.IsWellFormed(pin))
        {
            throw new ArgumentException($"A PIN must consist of exactly {PinPolicy.Length} digits.", nameof(pin));
        }

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Derive(pin, salt, _iterations, HashSize);
        return string.Join(
            Separator,
            Algorithm,
            _iterations.ToString(CultureInfo.InvariantCulture),
            Convert.ToBase64String(salt),
            Convert.ToBase64String(hash));
    }

    /// <inheritdoc />
    public bool Verify(string pin, string storedHash)
    {
        if (!PinPolicy.IsWellFormed(pin) || !TryParse(storedHash, out var iterations, out var salt, out var expected))
        {
            return false;
        }

        var actual = Derive(pin, salt, iterations, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    private static byte[] Derive(string pin, byte[] salt, int iterations, int length) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(pin), salt, iterations, HashAlgorithmName.SHA256, length);

    private static bool TryParse(string? storedHash, out int iterations, out byte[] salt, out byte[] hash)
    {
        iterations = 0;
        salt = hash = Array.Empty<byte>();

        var parts = storedHash?.Split(Separator);
        if (parts is not { Length: 4 }
            || parts[0] != Algorithm
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out iterations)
            || iterations < 1)
        {
            return false;
        }

        try
        {
            salt = Convert.FromBase64String(parts[2]);
            hash = Convert.FromBase64String(parts[3]);
        }
        catch (FormatException)
        {
            return false;
        }

        return salt.Length > 0 && hash.Length > 0;
    }
}
