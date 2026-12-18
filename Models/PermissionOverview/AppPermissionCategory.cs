namespace Erinnerfant.Models.PermissionOverview;

/// <summary>Groups of the central permissions overview (issue #124).</summary>
public enum AppPermissionCategory
{
    /// <summary>Runtime permissions that Android asks for in a dialog.</summary>
    Runtime,

    /// <summary>Special permissions and system roles granted in the Android system settings.</summary>
    SpecialAccess,
}
