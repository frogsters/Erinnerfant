namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Asks the user for the runtime permission to read the address book.
/// </summary>
public interface IContactPermissionService
{
    /// <summary>Requests read access to the address book. Never throws; a refusal is reported through the return value.</summary>
    /// <returns><c>true</c> if the address book may be read afterwards.</returns>
    Task<bool> RequestAccessAsync();
}
