using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Security.Maui;

/// <summary>
/// <see cref="ISecureKeyValueStore"/> backed by MAUI <see cref="ISecureStorage"/>
/// (Android Keystore, iOS Keychain).
/// </summary>
/// <remarks>
/// Read errors are logged and rethrown instead of being reported as a missing value, so a damaged
/// keystore never looks like "no admin PIN set up" (fail closed).
/// </remarks>
public sealed class SecureStorageKeyValueStore : ISecureKeyValueStore
{
    private readonly ISecureStorage _secureStorage;
    private readonly ILogger<SecureStorageKeyValueStore> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SecureStorageKeyValueStore"/> class.
    /// </summary>
    public SecureStorageKeyValueStore(ISecureStorage secureStorage, ILogger<SecureStorageKeyValueStore> logger)
    {
        _secureStorage = secureStorage;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<string?> GetAsync(string key)
    {
        try
        {
            return await _secureStorage.GetAsync(key).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Reading {Key} from secure storage failed", key);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task SetAsync(string key, string value)
    {
        try
        {
            await _secureStorage.SetAsync(key, value).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Writing {Key} to secure storage failed", key);
            throw;
        }
    }

    /// <inheritdoc />
    public Task RemoveAsync(string key)
    {
        _secureStorage.Remove(key);
        return Task.CompletedTask;
    }
}
