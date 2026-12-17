namespace Erinnerfant.Services.Clock;

/// <summary>
/// <see cref="IAlarmPermissionService"/> for platforms without alarm permissions.
/// </summary>
public sealed class UnsupportedAlarmPermissionService : IAlarmPermissionService
{
    /// <inheritdoc />
    public AlarmPermissionStatus GetStatus() => AlarmPermissionStatus.Granted;

    /// <inheritdoc />
    public void OpenSettings()
    {
    }
}
