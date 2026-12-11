namespace Erinnerfant.Services.Security;

/// <summary>
/// Encrypted key-value storage for secrets such as PIN hashes (platform keystore / keychain).
/// </summary>
public interface ISecureKeyValueStore
{
    /// <summary>Gets the value stored under <paramref name="key"/>, or <c>null</c> if there is none.</summary>
    Task<string?> GetAsync(string key);

    /// <summary>Stores <paramref name="value"/> under <paramref name="key"/>, replacing any previous value.</summary>
    Task SetAsync(string key, string value);

    /// <summary>Removes the value stored under <paramref name="key"/>; unknown keys are ignored.</summary>
    Task RemoveAsync(string key);
}
