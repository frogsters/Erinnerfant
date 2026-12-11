namespace Erinnerfant.Services.Features;

/// <summary>
/// MVP <see cref="IPackageEntitlementProvider"/> entitling every package; the admin's switches alone
/// decide what is available.
/// </summary>
public sealed class LocalPackageEntitlementProvider : IPackageEntitlementProvider
{
    /// <inheritdoc />
    /// <remarks>Local entitlements never change, so the event is never raised.</remarks>
    public event EventHandler? EntitlementsChanged
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public bool IsEntitled(string packageName) => true;

    /// <inheritdoc />
    public Task RefreshAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
