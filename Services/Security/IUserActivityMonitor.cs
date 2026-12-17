namespace Erinnerfant.Services.Security;

/// <summary>
/// Remembers when the person at the device last touched the app, e.g. to end an idle caregiver mode.
/// </summary>
public interface IUserActivityMonitor
{
    /// <summary>Gets the time of the last reported interaction; the creation time until the first one.</summary>
    DateTimeOffset LastActivity { get; }

    /// <summary>Records an interaction now; cheap enough to be called for every touch, from any thread.</summary>
    void ReportActivity();
}
