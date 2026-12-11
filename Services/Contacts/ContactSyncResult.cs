namespace Erinnerfant.Services.Contacts;

/// <summary>Outcome of <see cref="IContactSyncService.SyncAsync"/>.</summary>
/// <param name="Status">Whether the sync ran or why not.</param>
/// <param name="Added">Number of contacts imported for the first time.</param>
/// <param name="Updated">Number of known contacts whose name, numbers, e-mail address or photo changed.</param>
/// <param name="Deactivated">Number of contacts no longer in the address book, now marked inactive.</param>
/// <param name="Reactivated">Number of inactive contacts back in the address book, active again with group and rating.</param>
public sealed record ContactSyncResult(
    ContactSyncStatus Status,
    int Added = 0,
    int Updated = 0,
    int Deactivated = 0,
    int Reactivated = 0);

/// <summary>Status of a <see cref="ContactSyncResult"/>.</summary>
public enum ContactSyncStatus
{
    /// <summary>The address book was read and the contacts were updated.</summary>
    Completed,

    /// <summary>The Contacts feature is switched off.</summary>
    FeatureDisabled,

    /// <summary>The platform cannot read the address book.</summary>
    Unsupported,

    /// <summary>The permission to read the address book is missing.</summary>
    NoAccess
}
