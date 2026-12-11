namespace Erinnerfant.Services.Calls;

/// <summary>
/// Asks the user for the runtime permissions of the call log integration.
/// </summary>
public interface ICallPermissionService
{
    /// <summary>
    /// Requests access to the call log and, where required, to notifications. Never throws; denied
    /// permissions are reported through the return value.
    /// </summary>
    /// <returns><c>true</c> if the call log may be read afterwards.</returns>
    Task<bool> RequestAccessAsync();
}
