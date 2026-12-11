namespace Erinnerfant.Services.Ai;

/// <summary>
/// Configuration of the Erinnerfant backend used by <see cref="IAiBackendClient"/>.
/// </summary>
/// <remarks>
/// <see cref="BaseAddress"/> is the address of our own ASP.NET Core backend, which holds the AI provider
/// credentials. Never configure the endpoint of an AI provider here: the app must not talk to it directly.
/// </remarks>
public sealed class AiBackendOptions
{
    /// <summary>Default relative path of the backend health endpoint.</summary>
    public const string DefaultHealthPath = "health";

    private readonly Uri? _baseAddress;

    /// <summary>
    /// Gets the HTTPS base address of the Erinnerfant backend, or <c>null</c> while no backend exists
    /// (AI requests then report <see cref="AiServiceStatus.Unavailable"/>).
    /// </summary>
    /// <exception cref="ArgumentException">The address is not an absolute HTTPS URI.</exception>
    public Uri? BaseAddress
    {
        get => _baseAddress;
        init
        {
            if (value is not null && (!value.IsAbsoluteUri || value.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException("The AI backend must be an absolute HTTPS address.", nameof(value));
            }

            _baseAddress = value;
        }
    }

    /// <summary>Gets the path of the health endpoint relative to <see cref="BaseAddress"/>.</summary>
    public string HealthPath { get; init; } = DefaultHealthPath;

    /// <summary>Gets the timeout of the reachability check, kept short so the UI never waits long.</summary>
    public TimeSpan ReachabilityTimeout { get; init; } = TimeSpan.FromSeconds(5);
}
