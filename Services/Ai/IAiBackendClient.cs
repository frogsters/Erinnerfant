namespace Erinnerfant.Services.Ai;

/// <summary>
/// Connection to the Erinnerfant backend (ASP.NET Core) that forwards AI requests to the AI provider.
/// </summary>
/// <remarks>
/// This is the only network path for AI features. It must only ever point to our own backend
/// (<see cref="AiBackendOptions.BaseAddress"/>), never to an external AI provider.
/// </remarks>
public interface IAiBackendClient
{
    /// <summary>Gets a value indicating whether a backend address is configured.</summary>
    bool IsConfigured { get; }

    /// <summary>Checks whether the backend answers its health endpoint; never throws for network errors.</summary>
    /// <returns><c>false</c> if the backend is not configured, unreachable or unhealthy.</returns>
    Task<bool> IsReachableAsync(CancellationToken cancellationToken = default);
}
