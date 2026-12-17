namespace Erinnerfant.Services.Clock;

/// <summary>
/// Reads and requests what the alarms need from the system (issue #106). Every member is safe to call and never throws.
/// </summary>
public interface IAlarmPermissionService
{
    /// <summary>Gets the current status.</summary>
    AlarmPermissionStatus GetStatus();

    /// <summary>Opens the system setting of the first missing permission; does nothing when all are granted.</summary>
    void OpenSettings();
}
