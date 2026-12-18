using Erinnerfant.Models.PermissionOverview;

namespace Erinnerfant.Services.PermissionOverview;

/// <summary>
/// Platform access to the grant state and the grant actions of the catalog entries (issue #124). Implementations reuse the
/// existing permission services and never throw.
/// </summary>
public interface IPermissionPlatform
{
    /// <summary>Gets a value indicating whether the platform has Android permissions at all.</summary>
    bool IsSupported { get; }

    /// <summary>Reads the current grant state of <paramref name="id"/>.</summary>
    AppPermissionGrantState GetState(AppPermissionId id);

    /// <summary>Gets whether the action of a missing <paramref name="id"/> shows the Android permission dialog.</summary>
    bool CanRequestDirectly(AppPermissionId id);

    /// <summary>
    /// Requests <paramref name="id"/> or opens the matching system settings page. A runtime permission that Android no longer
    /// asks for (permanently denied) falls back to the app info page.
    /// </summary>
    Task RequestAsync(AppPermissionId id);
}

/// <summary><see cref="IPermissionPlatform"/> of platforms without Android permissions.</summary>
public sealed class UnsupportedPermissionPlatform : IPermissionPlatform
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public AppPermissionGrantState GetState(AppPermissionId id) => AppPermissionGrantState.Unsupported;

    /// <inheritdoc />
    public bool CanRequestDirectly(AppPermissionId id) => false;

    /// <inheritdoc />
    public Task RequestAsync(AppPermissionId id) => Task.CompletedTask;
}
