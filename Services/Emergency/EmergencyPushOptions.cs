namespace Erinnerfant.Services.Emergency;

/// <summary>
/// Configuration of the push backend used by <see cref="HttpEmergencyPushClient"/>.
/// </summary>
public sealed class EmergencyPushOptions
{
    /// <summary>Default path of the endpoint receiving help requests, relative to <see cref="BaseAddress"/>.</summary>
    public const string DefaultAlertPath = "emergency/alerts";

    private readonly Uri? _baseAddress;

    /// <summary>
    /// Gets the HTTPS base address of the Erinnerfant backend, or <c>null</c> while no backend exists
    /// (help requests are then kept on the device as <c>QueuedOffline</c>).
    /// </summary>
    /// <exception cref="ArgumentException">The address is not an absolute HTTPS URI.</exception>
    public Uri? BaseAddress
    {
        get => _baseAddress;
        init
        {
            if (value is not null && (!value.IsAbsoluteUri || value.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException("The push backend must be an absolute HTTPS address.", nameof(value));
            }

            _baseAddress = value;
        }
    }

    /// <summary>Gets the path of the alert endpoint relative to <see cref="BaseAddress"/>.</summary>
    public string AlertPath { get; init; } = DefaultAlertPath;

    /// <summary>Gets the timeout of one send attempt.</summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(15);
}
