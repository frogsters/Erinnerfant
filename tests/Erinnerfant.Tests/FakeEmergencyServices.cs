using Erinnerfant.Services.Emergency;
using Erinnerfant.Services.Network;
using Erinnerfant.Services.Places;

namespace Erinnerfant.Tests;

/// <summary>A push backend recording the sent help requests and answering with <see cref="Result"/>.</summary>
internal sealed class FakeEmergencyPushClient : IEmergencyPushClient
{
    public bool IsConfigured { get; set; } = true;

    public EmergencyPushResult Result { get; set; } = EmergencyPushResult.Accepted;

    public Exception? Failure { get; set; }

    public List<EmergencyPushMessage> Sent { get; } = new();

    public Task<EmergencyPushResult> SendAsync(EmergencyPushMessage message, CancellationToken cancellationToken = default)
    {
        Sent.Add(message);
        return Failure is null ? Task.FromResult(Result) : Task.FromException<EmergencyPushResult>(Failure);
    }
}

/// <summary>Connectivity with a settable state.</summary>
internal sealed class FakeConnectivityChecker : IConnectivityChecker
{
    public bool HasInternetAccess { get; set; } = true;
}

/// <summary>A location provider returning <see cref="Location"/>.</summary>
internal sealed class FakeEmergencyLocationProvider : IEmergencyLocationProvider
{
    public static readonly EmergencyLocation Vienna = new(
        new GeoCoordinate(48.2082, 16.3738), 15, new DateTimeOffset(2026, 12, 11, 13, 59, 0, TimeSpan.Zero), IsLastKnown: false);

    public EmergencyLocation? Location { get; set; } = Vienna;

    public Exception? Failure { get; set; }

    public List<TimeSpan> Requests { get; } = new();

    /// <summary>When set, the lookup waits for it, like a slow GPS fix.</summary>
    public TaskCompletionSource? Gate { get; set; }

    public async Task<EmergencyLocation?> GetLocationAsync(TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        Requests.Add(timeout);
        if (Gate is not null)
        {
            await Gate.Task;
        }

        return Failure is null ? Location : throw Failure;
    }
}

/// <summary>A dialer recording the called numbers.</summary>
internal sealed class FakeEmergencyDialer : IEmergencyDialer
{
    public bool CanCall { get; set; } = true;

    public bool HasCallPermission { get; set; } = true;

    public int PermissionRequests { get; private set; }

    public List<string> Calls { get; } = new();

    public Task<bool> RequestCallPermissionAsync()
    {
        PermissionRequests++;
        return Task.FromResult(HasCallPermission);
    }

    public Task<bool> CallAsync(string phoneNumber)
    {
        Calls.Add(phoneNumber);
        return Task.FromResult(CanCall);
    }
}
