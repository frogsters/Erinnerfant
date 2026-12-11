using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Emergency;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class EmergencyAlertDispatcherTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 14, 0, 0, TimeSpan.Zero);

    private readonly TestDatabase _db = new();
    private readonly FakeEmergencyPushClient _push = new();
    private readonly FakeConnectivityChecker _connectivity = new();
    private readonly FixedTimeProvider _time = new(Now);
    private readonly EmergencyAlertDispatcher _dispatcher;

    public EmergencyAlertDispatcherTests()
    {
        _dispatcher = CreateDispatcher(_db.People, _db.EmergencyAlerts);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task Dispatch_SendsTheLocationToAllAdminContactsOnly()
    {
        var senior = await AddPersonAsync("Maria", PersonRole.User, isPrimary: true);
        var anna = await AddPersonAsync("Anna", PersonRole.Admin);
        var peter = await AddPersonAsync("Peter", PersonRole.Admin);
        await AddPersonAsync("Nachbar", PersonRole.User);

        var result = await _dispatcher.DispatchAsync(FakeEmergencyLocationProvider.Vienna, "Maria braucht Hilfe.");

        Assert.Equal(EmergencyAlertStatus.Sent, result.Status);
        Assert.Equal(2, result.RecipientCount);
        Assert.True(result.HasLocation);
        var message = Assert.Single(_push.Sent);
        Assert.Equal(new[] { anna.Id, peter.Id }.Order(), message.Recipients.Select(r => r.PersonId).Order());
        Assert.Equal(FakeEmergencyLocationProvider.Vienna, message.Location);
        Assert.Equal(senior.Name, message.SenderName);
        Assert.Equal("Maria braucht Hilfe.", message.Message);
        Assert.Equal(result.AlertId, message.AlertId);

        var stored = await _db.EmergencyAlerts.GetAsync(result.AlertId);
        Assert.NotNull(stored);
        Assert.Equal(EmergencyAlertStatus.Sent, stored.Status);
        Assert.Equal(48.2082, stored.Latitude);
        Assert.Equal(16.3738, stored.Longitude);
        Assert.Equal(Now.UtcDateTime, stored.SentAtUtc);
    }

    [Fact]
    public async Task Dispatch_WithoutLocation_StillSendsTheRequest()
    {
        await AddPersonAsync("Anna", PersonRole.Admin);

        var result = await _dispatcher.DispatchAsync(null, null);

        Assert.Equal(EmergencyAlertStatus.Sent, result.Status);
        Assert.False(result.HasLocation);
        Assert.Null(Assert.Single(_push.Sent).Location);
        Assert.False((await _db.EmergencyAlerts.GetAsync(result.AlertId))!.HasLocation);
    }

    [Fact]
    public async Task Dispatch_WithoutAdminContacts_StoresTheRequestAndSendsNothing()
    {
        await AddPersonAsync("Maria", PersonRole.User, isPrimary: true);

        var result = await _dispatcher.DispatchAsync(FakeEmergencyLocationProvider.Vienna, null);

        Assert.Equal(EmergencyAlertStatus.NoRecipients, result.Status);
        Assert.Equal(0, result.RecipientCount);
        Assert.Empty(_push.Sent);
        Assert.Equal(EmergencyAlertStatus.NoRecipients, (await _db.EmergencyAlerts.GetAsync(result.AlertId))?.Status);
    }

    [Fact]
    public async Task Dispatch_WithoutPushBackend_KeepsTheRequestOffline()
    {
        await AddPersonAsync("Anna", PersonRole.Admin);
        _push.IsConfigured = false;

        var result = await _dispatcher.DispatchAsync(FakeEmergencyLocationProvider.Vienna, null);

        Assert.Equal(EmergencyAlertStatus.QueuedOffline, result.Status);
        Assert.Empty(_push.Sent);
        Assert.Equal(EmergencyAlertStatus.QueuedOffline, (await _db.EmergencyAlerts.GetAsync(result.AlertId))?.Status);
    }

    [Fact]
    public async Task Dispatch_WithoutInternet_KeepsTheRequestOffline()
    {
        await AddPersonAsync("Anna", PersonRole.Admin);
        _connectivity.HasInternetAccess = false;

        var result = await _dispatcher.DispatchAsync(FakeEmergencyLocationProvider.Vienna, null);

        Assert.Equal(EmergencyAlertStatus.QueuedOffline, result.Status);
        Assert.Empty(_push.Sent);
    }

    [Theory]
    [InlineData(EmergencyPushResult.Unreachable, EmergencyAlertStatus.QueuedOffline)]
    [InlineData(EmergencyPushResult.NotConfigured, EmergencyAlertStatus.QueuedOffline)]
    [InlineData(EmergencyPushResult.Rejected, EmergencyAlertStatus.Failed)]
    public async Task Dispatch_MapsTheBackendAnswer(EmergencyPushResult answer, EmergencyAlertStatus expected)
    {
        await AddPersonAsync("Anna", PersonRole.Admin);
        _push.Result = answer;

        var result = await _dispatcher.DispatchAsync(null, null);

        Assert.Equal(expected, result.Status);
        Assert.Equal(expected, (await _db.EmergencyAlerts.GetAsync(result.AlertId))?.Status);
    }

    [Fact]
    public async Task Dispatch_WhenThePushClientThrows_ReportsFailedWithoutThrowing()
    {
        await AddPersonAsync("Anna", PersonRole.Admin);
        _push.Failure = new InvalidOperationException("Boom");

        var result = await _dispatcher.DispatchAsync(FakeEmergencyLocationProvider.Vienna, null);

        Assert.Equal(EmergencyAlertStatus.Failed, result.Status);
        Assert.Equal(1, result.RecipientCount);
        Assert.Equal(EmergencyAlertStatus.Failed, (await _db.EmergencyAlerts.GetAsync(result.AlertId))?.Status);
    }

    [Fact]
    public async Task Dispatch_WhenStorageFails_StillSendsTheRequest()
    {
        await AddPersonAsync("Anna", PersonRole.Admin);
        var dispatcher = CreateDispatcher(_db.People, new FailingAlertRepository());

        var result = await dispatcher.DispatchAsync(FakeEmergencyLocationProvider.Vienna, null);

        Assert.Equal(EmergencyAlertStatus.Sent, result.Status);
        Assert.Single(_push.Sent);
    }

    [Fact]
    public async Task RetryQueued_SendsRecentQueuedRequestsAgain()
    {
        await AddPersonAsync("Anna", PersonRole.Admin);
        _connectivity.HasInternetAccess = false;
        var queued = await _dispatcher.DispatchAsync(FakeEmergencyLocationProvider.Vienna, "Hilfe");
        _connectivity.HasInternetAccess = true;
        _time.Now = Now.AddMinutes(5);

        var delivered = await _dispatcher.RetryQueuedAsync();

        Assert.Equal(1, delivered);
        var message = Assert.Single(_push.Sent);
        Assert.Equal(queued.AlertId, message.AlertId);
        Assert.Equal(FakeEmergencyLocationProvider.Vienna.Coordinate, message.Location?.Coordinate);
        Assert.Equal(Now, message.CreatedAtUtc);
        Assert.Equal(EmergencyAlertStatus.Sent, (await _db.EmergencyAlerts.GetAsync(queued.AlertId))?.Status);
    }

    [Fact]
    public async Task RetryQueued_SkipsStaleRequestsAndWaitsForTheBackend()
    {
        await AddPersonAsync("Anna", PersonRole.Admin);
        _push.IsConfigured = false;
        var queued = await _dispatcher.DispatchAsync(null, null);

        Assert.Equal(0, await _dispatcher.RetryQueuedAsync());

        _push.IsConfigured = true;
        _time.Now = Now.AddHours(2);
        Assert.Equal(0, await _dispatcher.RetryQueuedAsync());
        Assert.Empty(_push.Sent);
        Assert.Equal(EmergencyAlertStatus.QueuedOffline, (await _db.EmergencyAlerts.GetAsync(queued.AlertId))?.Status);
    }

    [Fact]
    public async Task MarkCallPlaced_NotesTheCallOnTheStoredRequest()
    {
        await AddPersonAsync("Anna", PersonRole.Admin);
        var result = await _dispatcher.DispatchAsync(null, null);

        await _dispatcher.MarkCallPlacedAsync(result.AlertId);
        await _dispatcher.MarkCallPlacedAsync(Guid.NewGuid());

        Assert.True((await _db.EmergencyAlerts.GetAsync(result.AlertId))?.IsCallPlaced);
    }

    private EmergencyAlertDispatcher CreateDispatcher(IPersonRepository people, IEmergencyAlertRepository alerts) => new(
        people, alerts, _push, _connectivity, new EmergencyOptions(), _time, NullLogger<EmergencyAlertDispatcher>.Instance);

    private async Task<Person> AddPersonAsync(string name, PersonRole role, bool isPrimary = false)
    {
        var person = new Person { Id = Guid.NewGuid(), Name = name, Role = role, IsPrimaryUser = isPrimary };
        await _db.People.SavePersonAsync(person);
        return person;
    }

    private sealed class FailingAlertRepository : IEmergencyAlertRepository
    {
        public Task SaveAsync(EmergencyAlertRecord alert) => throw new IOException("Disk full");

        public Task<EmergencyAlertRecord?> GetAsync(Guid id) => throw new IOException("Disk full");

        public Task<IReadOnlyList<EmergencyAlertRecord>> GetRecentAsync(int maxCount) => throw new IOException("Disk full");

        public Task<IReadOnlyList<EmergencyAlertRecord>> GetQueuedAsync(DateTime sinceUtc) => throw new IOException("Disk full");
    }
}
