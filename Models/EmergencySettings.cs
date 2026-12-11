using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// Settings of the help button, managed by the admin. A single row in SQLite, so they apply to this
/// installation only.
/// </summary>
public class EmergencySettings
{
    /// <summary>Primary key of the only row.</summary>
    public const int SingletonId = 1;

    /// <summary>Gets or sets the primary key, always <see cref="SingletonId"/>.</summary>
    [PrimaryKey]
    public int Id { get; set; } = SingletonId;

    /// <summary>Gets or sets the name of the first emergency contact, e.g. "Tochter Anna".</summary>
    public string? EmergencyContactName { get; set; }

    /// <summary>Gets or sets the normalized phone number of the first emergency contact.</summary>
    public string? EmergencyPhoneNumber { get; set; }

    /// <summary>Gets or sets a value indicating whether the first emergency contact is called automatically; off by default.</summary>
    public bool IsAutoCallEnabled { get; set; }

    /// <summary>Gets a value indicating whether the automatic call is switched on and has a number to call.</summary>
    [Ignore]
    public bool ShouldAutoCall => IsAutoCallEnabled && !string.IsNullOrWhiteSpace(EmergencyPhoneNumber);
}
