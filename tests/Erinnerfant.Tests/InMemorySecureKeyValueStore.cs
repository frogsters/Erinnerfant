using Erinnerfant.Services.Security;

namespace Erinnerfant.Tests;

/// <summary>
/// <see cref="ISecureKeyValueStore"/> keeping values in memory, exposing them for assertions.
/// </summary>
internal sealed class InMemorySecureKeyValueStore : ISecureKeyValueStore
{
    public Dictionary<string, string> Values { get; } = new();

    public Task<string?> GetAsync(string key) =>
        Task.FromResult(Values.TryGetValue(key, out var value) ? value : null);

    public Task SetAsync(string key, string value)
    {
        Values[key] = value;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key)
    {
        Values.Remove(key);
        return Task.CompletedTask;
    }
}
