namespace Erinnerfant.Services.Security;

/// <summary>
/// In-memory <see cref="IExternalSystemUiGuard"/>.
/// </summary>
public sealed class ExternalSystemUiGuard : IExternalSystemUiGuard
{
    private volatile bool _isPending;

    /// <inheritdoc />
    public bool IsPending => _isPending;

    /// <inheritdoc />
    public void Begin() => _isPending = true;

    /// <inheritdoc />
    public void End() => _isPending = false;
}
