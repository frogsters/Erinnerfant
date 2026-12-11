namespace Erinnerfant.Services.Ai;

/// <summary>
/// Outcome of a call to <see cref="IAiService"/>.
/// </summary>
public enum AiServiceStatus
{
    /// <summary>The request was processed; <see cref="AiResult{T}.Value"/> holds the result.</summary>
    Success,

    /// <summary>The AI helper package or the requested AI feature is switched off (the default).</summary>
    Disabled,

    /// <summary>The device has no internet access.</summary>
    Offline,

    /// <summary>The Erinnerfant backend is not configured, not reachable or cannot process the request yet.</summary>
    Unavailable,

    /// <summary>An unexpected error occurred; it has been logged.</summary>
    Error
}
