namespace Erinnerfant.Models.PermissionOverview;

/// <summary>
/// One entry of the central permissions overview (issue #124).
/// </summary>
/// <param name="Id">Identifier of the permission or role.</param>
/// <param name="Category">Group the entry is shown in.</param>
/// <param name="ManifestPermissions">
/// Android permission names (without the <c>android.permission.</c> prefix) declared in <c>AndroidManifest.xml</c> that this
/// entry accounts for; empty for system roles and special access that need no manifest permission.
/// </param>
/// <param name="TitleKey">Resource name of the entry title.</param>
/// <param name="DescriptionKey">Resource name of the plain explanation why Erinnerfant needs it.</param>
/// <param name="IsOptional">Whether the entry is an optional role that Erinnerfant works without.</param>
public sealed record AppPermissionDefinition(
    AppPermissionId Id,
    AppPermissionCategory Category,
    IReadOnlyList<string> ManifestPermissions,
    string TitleKey,
    string DescriptionKey,
    bool IsOptional = false);
