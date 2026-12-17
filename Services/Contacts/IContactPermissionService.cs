namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Asks the user for the runtime permissions to read and to change the address book.
/// </summary>
public interface IContactPermissionService
{
    /// <summary>Requests read access to the address book. Never throws; a refusal is reported through the return value.</summary>
    /// <returns><c>true</c> if the address book may be read afterwards.</returns>
    Task<bool> RequestAccessAsync();

    /// <summary>
    /// Requests write access to the address book for the phonebook of the phone page (issue #97). Never throws; a refusal is
    /// reported through the return value.
    /// </summary>
    /// <returns><c>true</c> if contacts may be added, changed and deleted afterwards.</returns>
    Task<bool> RequestWriteAccessAsync();
}
