namespace Erinnerfant.Services.Emergency;

/// <summary>Outcome of handing a help request to the push backend.</summary>
public enum EmergencyPushResult
{
    /// <summary>The backend accepted the request.</summary>
    Accepted,

    /// <summary>No push backend is configured in this build.</summary>
    NotConfigured,

    /// <summary>The backend could not be reached; the request can be sent again later.</summary>
    Unreachable,

    /// <summary>The backend refused the request; sending it again would not help.</summary>
    Rejected
}
