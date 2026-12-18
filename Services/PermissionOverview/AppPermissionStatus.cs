using Erinnerfant.Models.PermissionOverview;

namespace Erinnerfant.Services.PermissionOverview;

/// <summary>
/// Live status of one catalog entry (issue #124).
/// </summary>
/// <param name="Definition">Catalog entry.</param>
/// <param name="State">Grant state on this device.</param>
/// <param name="IsFeatureActive">Whether the app function using it is switched on.</param>
/// <param name="CanRequestDirectly">Whether the action shows the Android permission dialog instead of opening system settings.</param>
/// <param name="NeedsDefaultDialerFirst">
/// Whether <c>READ_CALL_LOG</c> may not be requested yet because Erinnerfant is not the default phone app (<c>ROLE_DIALER</c>);
/// the action then asks for the phone app role first (issue #148).
/// </param>
public sealed record AppPermissionStatus(
    AppPermissionDefinition Definition,
    AppPermissionGrantState State,
    bool IsFeatureActive,
    bool CanRequestDirectly,
    bool NeedsDefaultDialerFirst = false)
{
    /// <summary>Gets the identifier of the entry.</summary>
    public AppPermissionId Id => Definition.Id;

    /// <summary>Gets a value indicating whether the permission or role counts as granted.</summary>
    public bool IsGranted => State is AppPermissionGrantState.Granted or AppPermissionGrantState.NotRequiredOnThisVersion;

    /// <summary>Gets a value indicating whether the entry applies to this device at all.</summary>
    public bool IsApplicable => State != AppPermissionGrantState.Unsupported;

    /// <summary>Gets a value indicating whether the entry is optional: an optional role or a function currently switched off.</summary>
    public bool IsOptional => Definition.IsOptional || !IsFeatureActive;
}
