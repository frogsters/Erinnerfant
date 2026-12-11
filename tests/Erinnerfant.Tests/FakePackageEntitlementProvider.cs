using Erinnerfant.Services.Features;

namespace Erinnerfant.Tests;

/// <summary>
/// Entitlement provider whose entitled packages can be changed by a test.
/// </summary>
internal sealed class FakePackageEntitlementProvider : IPackageEntitlementProvider
{
    private readonly HashSet<string> _notEntitled = new(StringComparer.Ordinal);

    public event EventHandler? EntitlementsChanged;

    public bool ThrowOnRefresh { get; set; }

    public bool IsEntitled(string packageName) => !_notEntitled.Contains(packageName);

    public Task RefreshAsync(CancellationToken cancellationToken = default) =>
        ThrowOnRefresh ? throw new HttpRequestException("License server unreachable") : Task.CompletedTask;

    public void SetEntitled(string packageName, bool isEntitled)
    {
        if (isEntitled)
        {
            _notEntitled.Remove(packageName);
        }
        else
        {
            _notEntitled.Add(packageName);
        }

        EntitlementsChanged?.Invoke(this, EventArgs.Empty);
    }
}
