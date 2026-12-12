using Erinnerfant.Models;
using Erinnerfant.Services.Emergency;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>The call and the location text message run in parallel (issue #51).</summary>
public sealed class EmergencyParallelHelpTests : IAsyncLifetime
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

    private readonly TestDatabase _db = new();
    private readonly FakeEmergencyLocationProvider _location = new();
    private readonly ThrowingEmergencyDialer _dialer = new();
    private readonly FakeEmergencySmsSender _sms = new();
    private readonly EmergencyOptions _options = new() { LocationTimeout = TimeSpan.FromSeconds(10), SmsTimeout = TimeSpan.FromSeconds(10) };
    private readonly EmergencyAlertDispatcher _dispatcher;

    public EmergencyParallelHelpTests()
    {
        _dispatcher = new EmergencyAlertDispatcher(
            _db.People, _db.EmergencyAlerts, new FakeEmergencyPushClient(), new FakeConnectivityChecker(), _options,
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 12, 20, 0, 0, TimeSpan.Zero)), NullLogger<EmergencyAlertDispatcher>.Instance);
    }

    public async Task InitializeAsync()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria", IsPrimaryUser = true });
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Anna", Role = PersonRole.Admin });
        await _db.EmergencySettings.SaveAsync(new EmergencySettings { EmergencyPhoneNumber = "+436641234567", IsAutoCallEnabled = true });
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task TheCallStarts_BeforeASlowPositionArrives_AndIsNotedAfterwards()
    {
        _location.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var help = CreateService().SendHelpAsync();
        await WaitUntilAsync(() => _dialer.Calls.Count == 1);

        Assert.False(help.IsCompleted);
        Assert.Empty(_sms.Sent);

        _location.Gate.SetResult();
        var result = await help.WaitAsync(Wait);

        Assert.True(result.IsCallPlaced);
        Assert.True(result.Dispatch.HasLocation);
        Assert.Contains("maps.google.com", Assert.Single(_sms.Sent).Text, StringComparison.Ordinal);
        Assert.True((await _db.EmergencyAlerts.GetAsync(result.Dispatch.AlertId))?.IsCallPlaced);
    }

    [Fact]
    public async Task TheCallStarts_WhileASlowTextMessageIsStillSending()
    {
        _sms.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var help = CreateService().SendHelpAsync();
        await WaitUntilAsync(() => _sms.Sent.Count == 1);

        Assert.Single(_dialer.Calls);
        Assert.False(help.IsCompleted);

        _sms.Gate.SetResult();
        var result = await help.WaitAsync(Wait);

        Assert.True(result.IsCallPlaced);
        Assert.True((await _db.EmergencyAlerts.GetAsync(result.Dispatch.AlertId))?.IsCallPlaced);
    }

    [Fact]
    public async Task AFailingPosition_StillCallsAndSendsTheMessageWithoutLink()
    {
        _location.Failure = new InvalidOperationException("GPS off");

        var result = await CreateService().SendHelpAsync().WaitAsync(Wait);

        Assert.True(result.IsCallPlaced);
        Assert.False(result.Dispatch.HasLocation);
        Assert.DoesNotContain("maps.google.com", Assert.Single(_sms.Sent).Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AFailingMessage_StillCalls()
    {
        _sms.Throws = true;

        var result = await CreateService().SendHelpAsync().WaitAsync(Wait);

        Assert.True(result.IsCallPlaced);
        Assert.Equal(EmergencyAlertStatus.Sent, result.Dispatch.Status);
    }

    [Fact]
    public async Task AFailingCall_StillSendsTheMessageAndTheRequest()
    {
        _dialer.Throws = true;

        var result = await CreateService().SendHelpAsync().WaitAsync(Wait);

        Assert.False(result.IsCallPlaced);
        Assert.Single(_sms.Sent);
        Assert.Equal(EmergencyAlertStatus.Sent, result.Dispatch.Status);
        Assert.False((await _db.EmergencyAlerts.GetAsync(result.Dispatch.AlertId))?.IsCallPlaced);
    }

    [Fact]
    public async Task WithoutAutoCall_TheMessageAndTheRequestStillGoOut()
    {
        await _db.EmergencySettings.SaveAsync(new EmergencySettings { EmergencyPhoneNumber = "+436641234567", IsAutoCallEnabled = false });

        var result = await CreateService().SendHelpAsync().WaitAsync(Wait);

        Assert.False(result.IsCallPlaced);
        Assert.Empty(_dialer.Calls);
        Assert.Equal("+436641234567", Assert.Single(_sms.Sent).Number);
        Assert.Equal(EmergencyAlertStatus.Sent, result.Dispatch.Status);
    }

    [Fact]
    public async Task AFailingDispatcher_StillCallsAndSendsTheMessage()
    {
        var result = await CreateService(new ThrowingDispatcher()).SendHelpAsync().WaitAsync(Wait);

        Assert.True(result.IsCallPlaced);
        Assert.Equal(EmergencyAlertStatus.Failed, result.Dispatch.Status);
        Assert.Single(_sms.Sent);
    }

    [Fact]
    public void FromNetworkError_TellsAMissingNetworkApart()
    {
        Assert.Equal(EmergencySmsSendStatus.NoService, EmergencySmsSendResult.FromNetworkError(EmergencySmsSendResult.RadioOffErrorCode).Status);
        Assert.Equal(EmergencySmsSendStatus.NoService, EmergencySmsSendResult.FromNetworkError(EmergencySmsSendResult.NoServiceErrorCode).Status);
        var failed = EmergencySmsSendResult.FromNetworkError(1);
        Assert.Equal(EmergencySmsSendStatus.Failed, failed.Status);
        Assert.Equal(1, failed.ErrorCode);
        Assert.False(failed.IsHandedOver);
        Assert.True(new EmergencySmsSendResult(EmergencySmsSendStatus.HandedToSystem).IsHandedOver);
    }

    private EmergencyHelpService CreateService(IEmergencyAlertDispatcher? dispatcher = null) => new(
        _location, dispatcher ?? _dispatcher, _db.EmergencySettings, _dialer, _db.People, _options, NullLogger<EmergencyHelpService>.Instance, _sms);

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 500; i++)
        {
            if (condition())
            {
                return;
            }

            await Task.Delay(10);
        }

        Assert.Fail("The condition was not met in time.");
    }

    private sealed class ThrowingEmergencyDialer : IEmergencyDialer
    {
        public bool Throws { get; set; }

        public List<string> Calls { get; } = new();

        public Task<bool> RequestCallPermissionAsync() => Task.FromResult(true);

        public Task<bool> CallAsync(string phoneNumber)
        {
            lock (Calls)
            {
                Calls.Add(phoneNumber);
            }

            return Throws ? throw new InvalidOperationException("No phone app.") : Task.FromResult(true);
        }
    }

    private sealed class ThrowingDispatcher : IEmergencyAlertDispatcher
    {
        public Task<EmergencyDispatchResult> DispatchAsync(EmergencyLocation? location, string? message, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Database locked.");

        public Task<int> RetryQueuedAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);

        public Task MarkCallPlacedAsync(Guid alertId) => throw new InvalidOperationException("Database locked.");
    }
}
