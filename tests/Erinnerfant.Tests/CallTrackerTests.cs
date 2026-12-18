using Erinnerfant.Models;
using Erinnerfant.Services.Apps;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Guards the call detection without the device call log (issue #69).</summary>
public sealed class CallTrackerTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    private readonly TestDatabase _db = new();
    private readonly FixedTimeProvider _time = new(Start, TimeZoneInfo.Utc);
    private readonly FakeCallTrackingStore _store = new();
    private readonly FakeCallDetectionAccess _access = new();
    private readonly FakeCallNotificationService _notifications = new();
    private readonly FeatureFlagService _features;
    private readonly FakeMissedCallNoticeStore _missedCallStore = new();
    private readonly MissedCallNoticeService _missedCalls;
    private readonly CallTracker _tracker;

    public CallTrackerTests()
    {
        _features = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
        var history = new CallHistory(_store, _access);
        _missedCalls = new MissedCallNoticeService(_missedCallStore, new UnsupportedActiveNotificationSource(), _time, NullLogger<MissedCallNoticeService>.Instance);
        var callLog = new CallLogService(
            history, _notifications, _db.Calls, _db.Database, _db.People, _features,
            new ContactCallTracker(_db.Contacts, _db.Calls, history, new FakeSettingsService(), _time, NullLogger<ContactCallTracker>.Instance),
            _time, NullLogger<CallLogService>.Instance, _missedCalls, new NoCallbackSuggestions(), new FakeSettingsService());
        _tracker = new CallTracker(_store, callLog, _db.Contacts, _features, _missedCalls, _time, NullLogger<CallTracker>.Instance);
    }

    public Task InitializeAsync() => _features.InitializeAsync();

    public async Task DisposeAsync()
    {
        _features.Dispose();
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task IncomingAnsweredCall_IsRecordedWithItsTalkTimeAndAnnounced()
    {
        await _tracker.OnCallScreenedAsync("+43 664 1234567", CallDirection.Incoming);
        await _tracker.OnCallStateChangedAsync(CallState.Ringing);
        Advance(seconds: 8);
        await _tracker.OnCallStateChangedAsync(CallState.OffHook);
        Advance(seconds: 185);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);

        var call = Assert.Single(_store.History);
        Assert.Equal(CallDirection.Incoming, call.Direction);
        Assert.Equal(185, call.DurationSeconds);
        Assert.Equal("+43 664 1234567", call.PhoneNumber);
        Assert.Equal(Start.UtcDateTime, call.TimestampUtc);
        Assert.Single(_notifications.Shown);
        Assert.Null(_store.Session);
    }

    [Fact]
    public async Task IncomingCallNeverAnswered_IsMissedAndNotAnnounced()
    {
        await _tracker.OnCallStateChangedAsync(CallState.Ringing);
        await _tracker.OnCallScreenedAsync("06641234567", CallDirection.Incoming);
        Advance(seconds: 30);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);

        var call = Assert.Single(_store.History);
        Assert.Equal(CallDirection.Missed, call.Direction);
        Assert.Equal(0, call.DurationSeconds);
        Assert.Empty(_notifications.Shown);
    }

    [Fact]
    public async Task OutgoingCallFromTheTelephoneApp_IsRecordedAsOutgoing()
    {
        await _tracker.OnCallScreenedAsync("06641234567", CallDirection.Outgoing);
        await _tracker.OnCallStateChangedAsync(CallState.OffHook);
        Advance(seconds: 120);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);

        var call = Assert.Single(_store.History);
        Assert.Equal(CallDirection.Outgoing, call.Direction);
        Assert.Equal(120, call.DurationSeconds);
        Assert.Single(_notifications.Shown);
    }

    [Fact]
    public async Task ShortOutgoingCall_CountsAsNotConnected()
    {
        await _tracker.OnInAppCallStartedAsync("06641234567");
        await _tracker.OnCallStateChangedAsync(CallState.OffHook);
        Advance(seconds: CallTracker.MinimumOutgoingSeconds - 1);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);

        Assert.Equal(0, Assert.Single(_store.History).DurationSeconds);
        Assert.Empty(_notifications.Shown);
    }

    [Fact]
    public async Task InAppCallWithoutScreeningRole_IsTracked()
    {
        await _tracker.OnInAppCallStartedAsync("06641234567");
        Advance(seconds: 2);
        await _tracker.OnCallStateChangedAsync(CallState.OffHook);
        Advance(seconds: 90);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);

        var call = Assert.Single(_store.History);
        Assert.Equal(CallDirection.Outgoing, call.Direction);
        Assert.Equal(90, call.DurationSeconds);
    }

    [Fact]
    public async Task InAppCallAlsoScreened_IsRecordedOnce()
    {
        await _tracker.OnInAppCallStartedAsync("0664 123 45 67");
        await _tracker.OnCallScreenedAsync("+436641234567", CallDirection.Outgoing);
        await _tracker.OnCallStateChangedAsync(CallState.OffHook);
        await _tracker.OnCallStateChangedAsync(CallState.OffHook);
        Advance(seconds: 60);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);

        Assert.Single(_store.History);
        Assert.Single(_notifications.Shown);
        Assert.Single(await _db.Calls.GetSinceAsync(Start.UtcDateTime.AddDays(-1)));
    }

    [Fact]
    public async Task CallNobodyIdentified_IsDropped()
    {
        await _tracker.OnCallStateChangedAsync(CallState.Ringing);
        await _tracker.OnCallStateChangedAsync(CallState.OffHook);
        Advance(seconds: 60);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);

        Assert.Empty(_store.History);
        Assert.Null(_store.Session);
    }

    [Fact]
    public async Task UnknownNumber_IsRecordedWithTheNumberAsCaller()
    {
        await _tracker.OnCallScreenedAsync("+49 30 9999999", CallDirection.Incoming);
        await _tracker.OnCallStateChangedAsync(CallState.Ringing);
        await _tracker.OnCallStateChangedAsync(CallState.OffHook);
        Advance(seconds: 60);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);

        Assert.Null(Assert.Single(_store.History).ContactName);
        Assert.Equal("+49 30 9999999", Assert.Single(_notifications.Shown).CallerName);
    }

    [Fact]
    public async Task KnownContact_IsNamedByItsPhoneNumber()
    {
        var contactId = Guid.NewGuid();
        var contact = new SocialContact { Id = contactId, DeviceContactId = "1", DisplayName = "Anna" };
        var phone = new ContactPhoneNumber { Id = Guid.NewGuid(), ContactId = contactId, Number = "0664 1234567", MatchKey = PhoneNumberMatcher.GetMatchKey("0664 1234567")! };
        await _db.Contacts.ApplySyncAsync([new SocialContactDetails(contact, [phone])], []);

        await _tracker.OnCallScreenedAsync("+43 664 1234567", CallDirection.Incoming);
        await _tracker.OnCallStateChangedAsync(CallState.Ringing);
        await _tracker.OnCallStateChangedAsync(CallState.OffHook);
        Advance(seconds: 60);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);

        Assert.Equal("Anna", Assert.Single(_store.History).ContactName);
        Assert.Equal("Anna", Assert.Single(_notifications.Shown).CallerName);
    }

    [Fact]
    public async Task InAppCallNeverDialed_ExpiresAndDoesNotTakeOverTheNextCall()
    {
        await _tracker.OnInAppCallStartedAsync("06641234567");
        Advance(seconds: (int)CallTracker.IdentityWindow.TotalSeconds + 1);
        await _tracker.OnCallStateChangedAsync(CallState.OffHook);
        Advance(seconds: 60);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);

        Assert.Empty(_store.History);
    }

    [Fact]
    public async Task IncomingCallAfterAnUndialedInAppCall_KeepsOnlyTheIncomingCaller()
    {
        await _tracker.OnInAppCallStartedAsync("06641234567");
        await _tracker.OnCallStateChangedAsync(CallState.Ringing);
        await _tracker.OnCallScreenedAsync("+49 30 9999999", CallDirection.Incoming);
        await _tracker.OnCallStateChangedAsync(CallState.OffHook);
        Advance(seconds: 60);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);

        var call = Assert.Single(_store.History);
        Assert.Equal("+49 30 9999999", call.PhoneNumber);
        Assert.Equal(CallDirection.Incoming, call.Direction);
    }

    [Fact]
    public async Task SecondCallWaiting_DoesNotReplaceTheRunningCall()
    {
        await _tracker.OnCallScreenedAsync("06641234567", CallDirection.Outgoing);
        await _tracker.OnCallStateChangedAsync(CallState.OffHook);
        await _tracker.OnCallScreenedAsync("+49 30 9999999", CallDirection.Incoming);
        await _tracker.OnCallStateChangedAsync(CallState.Ringing);
        Advance(seconds: 60);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);

        Assert.Equal("06641234567", Assert.Single(_store.History).PhoneNumber);
    }

    [Fact]
    public async Task MissedCall_OpensTheMissedCallHint_EvenWhenNobodyIdentifiedIt()
    {
        await _tracker.OnCallStateChangedAsync(CallState.Ringing);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);
        await _tracker.OnCallScreenedAsync("+43 664 1234567", CallDirection.Incoming);
        await _tracker.OnCallStateChangedAsync(CallState.Ringing);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);

        Assert.Equal(2, _missedCalls.Count);
    }

    [Fact]
    public async Task AnsweredCall_LeavesTheHint_AndAnOutgoingCallClearsIt()
    {
        await _tracker.OnCallStateChangedAsync(CallState.Ringing);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);
        await _tracker.OnCallStateChangedAsync(CallState.Ringing);
        await _tracker.OnCallStateChangedAsync(CallState.OffHook);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);
        Assert.Equal(1, _missedCalls.Count);

        await _tracker.OnCallStateChangedAsync(CallState.OffHook);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);

        Assert.Equal(0, _missedCalls.Count);
    }

    [Fact]
    public async Task FeatureOff_RecordsNothing()
    {
        await _features.SetFeatureEnabledAsync(FeatureNames.CallLog, false);

        await _tracker.OnCallScreenedAsync("06641234567", CallDirection.Incoming);
        await _tracker.OnCallStateChangedAsync(CallState.Ringing);
        await _tracker.OnCallStateChangedAsync(CallState.OffHook);
        await _tracker.OnCallStateChangedAsync(CallState.Idle);

        Assert.Empty(_store.History);
    }

    [Fact]
    public async Task WithoutPhoneState_HistoryIsHidden()
    {
        _store.History.Add(new CallLogEntry { ExternalCallId = "tracked:1", PhoneNumber = "1", DurationSeconds = 60, Direction = CallDirection.Incoming, TimestampUtc = Start.UtcDateTime });
        var history = new CallHistory(_store, _access);
        Assert.Single(await history.GetRecentCallsAsync(10));

        _access.CanTrackCallState = false;

        Assert.False(history.HasAccess);
        Assert.Empty(await history.GetRecentCallsAsync(10));
    }

    [Fact]
    public void Serializer_RoundTripsSessionAndHistory()
    {
        var session = new CallSession { PhoneNumber = "0664", Direction = CallDirection.Incoming, StartedAtUtc = Start.UtcDateTime, RingingAtUtc = Start.UtcDateTime, StartedInApp = true };
        var entry = new CallLogEntry { ExternalCallId = "tracked:1", PhoneNumber = "0664", DurationSeconds = 5, Direction = CallDirection.Missed, TimestampUtc = Start.UtcDateTime };

        Assert.Equal(session, CallTrackingSerializer.DeserializeSession(CallTrackingSerializer.Serialize(session)));
        Assert.Equal(entry, Assert.Single(CallTrackingSerializer.DeserializeHistory(CallTrackingSerializer.Serialize([entry]))));
        Assert.Null(CallTrackingSerializer.DeserializeSession("{broken"));
        Assert.Empty(CallTrackingSerializer.DeserializeHistory(null));
    }

    [Fact]
    public async Task TrackingLauncher_ReportsTheCallBeforeDialing()
    {
        var inner = new RecordingLauncher();
        var launcher = new TrackingPhoneCallLauncher(inner, _tracker, NullLogger<TrackingPhoneCallLauncher>.Instance);

        Assert.True(await launcher.CallAsync("06641234567"));

        Assert.Equal("06641234567", _store.Session?.PhoneNumber);
        Assert.True(_store.Session?.StartedInApp);
        Assert.Equal(["06641234567"], inner.Numbers);
    }

    private void Advance(int seconds) => _time.Now = _time.Now.AddSeconds(seconds);

    private sealed class RecordingLauncher : IPhoneCallLauncher
    {
        public List<string> Numbers { get; } = new();

        public Task<bool> CallAsync(string phoneNumber)
        {
            Numbers.Add(phoneNumber);
            return Task.FromResult(true);
        }
    }
}
