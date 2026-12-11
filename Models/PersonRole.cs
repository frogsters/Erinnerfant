namespace Erinnerfant.Models;

/// <summary>
/// Role of a <see cref="Person"/> in the two-tier security concept.
/// </summary>
/// <remarks>
/// <see cref="User"/> is the zero value, so missing or migrated values never grant administration.
/// The role describes a person; unlocking the admin tier on the device always requires the admin PIN.
/// </remarks>
public enum PersonRole
{
    /// <summary>Senior using the daily functions (log, recall, lists, calls) without access to administration.</summary>
    User = 0,

    /// <summary>Family member or caregiver allowed to manage settings, people, roles and PINs.</summary>
    Admin = 1
}
