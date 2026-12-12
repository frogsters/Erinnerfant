namespace Erinnerfant.Services.Proactive;

/// <summary>Persists when the start page was last seen and last greeted (issue #37), so cooldowns survive restarts.</summary>
public interface IEngagementStateStore
{
    /// <summary>Gets or sets when the start page was last shown or left, in UTC.</summary>
    DateTimeOffset? LastSeenUtc { get; set; }

    /// <summary>Gets or sets when the start page last greeted, in UTC.</summary>
    DateTimeOffset? LastGreetingUtc { get; set; }
}
