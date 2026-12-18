using Erinnerfant.Models;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Features;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Covers issue #132: role-gated device call log behind <see cref="ICallHistory"/>, automatic fallback to call screening
/// and phone state when <c>ROLE_DIALER</c> is not held, and retroactive import without duplicating existing
/// <see cref="CallRecord"/>s.
/// </summary>
public sealed class Issue132DialerCallHistoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    private readonly TestDatabase _db = new();
    private readonly FixedTimeProvider _time = new(Now, TimeZoneInfo.Utc);
    private readonly FakeCallTrackingStore _trackingStore = new();
    private readonly FakeCallDetectionAccess _detectionAccess = new();
    private readonly FakeDefaultDialerService _dialer = new();
    private readonly FakeCallLogSource _callLogSource = new();
    private readonly FakeCallNotificationService _notifications = new();
    private readonly FakeMissedCallNoticeService _missedCalls = new();
    private readonly FeatureFlagService _features;
    private readonly CallHistory _history;
    private readonly CallLogService _service;

    public Issue132DialerCallHistoryTests()
    {
        _features = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
        _history = new CallHistory(_trackingStore, _detectionAccess, _dialer, _callLogSource);
        _service = new CallLogService(
            _history,
            _notifications,
            _db.Calls,
            _db.Database,
            _db.People,
            _features,
            new ContactCallTracker(_db.Contacts, _db.Calls, _history, new FakeSettingsService(), _time, NullLogger<ContactCallTracker>.Instance),
            _time,
            NullLogger<CallLogService>.Instance,
            _missedCalls, new NoCallbackSuggestions(), new FakeSettingsService());
    }

    public Task InitializeAsync() => _features.InitializeAsync();

    public async Task DisposeAsync()
    {
        _features.Dispose();
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task CallHistory_UsesDeviceCallLogWhileDialerRoleHeld_AndFallsBackAutomaticallyWhenRevoked()
    {
        var tracked = Entry("tracked:1", "+43 664 111", "Anna", CallDirection.Incoming, durationSeconds: 90, hoursAgo: 1);
        var device = Entry("calllog:42", "+43 664 222", "Berta", CallDirection.Outgoing, durationSeconds: 180, hoursAgo: 2);
        _trackingStore.SaveHistory([tracked]);
        _callLogSource.Entries.Add(device);

        // Role not held: never touches CallLogSource, falls back to tracked history.
        _dialer.IsDefaultDialer = false;
        _callLogSource.IsPermissionGranted = true;
        Assert.False(_history.IsUsingDeviceCallLog);
        var fallback = await _history.GetRecentCallsAsync(10);
        Assert.Equal(["tracked:1"], fallback.Select(c => c.ExternalCallId));
        Assert.Equal(0, _callLogSource.ReadCalls);

        // Role granted: switches to device call log.
        _dialer.IsDefaultDialer = true;
        Assert.True(_history.IsUsingDeviceCallLog);
        var fromDevice = await _history.GetRecentCallsAsync(10);
        Assert.Equal(["calllog:42"], fromDevice.Select(c => c.ExternalCallId));
        Assert.Equal(1, _callLogSource.ReadCalls);

        // Role revoked again: stops reading device call log immediately and returns to tracked history.
        _dialer.IsDefaultDialer = false;
        Assert.False(_history.IsUsingDeviceCallLog);
        var fallbackAgain = await _history.GetRecentCallsAsync(10);
        Assert.Equal(["tracked:1"], fallbackAgain.Select(c => c.ExternalCallId));
        Assert.Equal(1, _callLogSource.ReadCalls);
    }

    [Fact]
    public async Task CallHistory_NeverTouchesDeviceCallLog_WhenReadCallLogPermissionIsMissing()
    {
        _dialer.IsDefaultDialer = true;
        _callLogSource.IsPermissionGranted = false;
        _callLogSource.Entries.Add(Entry("calllog:1", "+43 664 111", "Anna", CallDirection.Incoming, 60, hoursAgo: 1));
        _trackingStore.SaveHistory([Entry("tracked:1", "+43 664 111", "Anna", CallDirection.Incoming, 60, hoursAgo: 1)]);

        Assert.False(_history.IsUsingDeviceCallLog);
        var calls = await _history.GetRecentCallsAsync(10);

        Assert.Equal(["tracked:1"], calls.Select(c => c.ExternalCallId));
        Assert.Equal(0, _callLogSource.ReadCalls);
    }

    [Fact]
    public async Task SyncCallHistory_ImportsRetroactively_DeduplicatesTrackedAndRepeatedRecords_AndUpdatesContactsAndMissedCalls()
    {
        _dialer.IsDefaultDialer = true;
        _callLogSource.IsPermissionGranted = true;

        var contact = new SocialContact { Id = Guid.NewGuid(), DisplayName = "Anna" };
        await _db.Contacts.ApplySyncAsync([new SocialContactDetails(contact, [new ContactPhoneNumber { Id = Guid.NewGuid(), ContactId = contact.Id, Number = "+43 664 111", MatchKey = PhoneNumberMatcher.GetMatchKey("+43 664 111")! }])], []);

        // Existing tracked record from before ROLE_DIALER was enabled (timestamp differs by 45 s).
        var alreadyTrackedTime = Now.UtcDateTime.AddHours(-5);
        await _db.Calls.TryAddAsync(new CallRecord
        {
            Id = Guid.NewGuid(),
            ExternalCallId = "tracked:999",
            PhoneNumber = "+43 664 111",
            ContactName = "Anna",
            Direction = CallDirection.Incoming,
            DurationSeconds = 120,
            TimestampUtc = alreadyTrackedTime,
        });

        _callLogSource.Entries.AddRange([
            // Duplicate of the tracked record (45 seconds later, same caller & direction) -> must be skipped.
            new CallLogEntry
            {
                ExternalCallId = "calllog:100",
                PhoneNumber = "0664 111",
                ContactName = "Anna",
                Direction = CallDirection.Incoming,
                DurationSeconds = 125,
                TimestampUtc = alreadyTrackedTime.AddSeconds(45),
            },
            // Older completed conversation -> imported without notification, updates contact's LastCalledAtUtc.
            Entry("calllog:101", "+43 664 111", "Anna", CallDirection.Outgoing, durationSeconds: 200, hoursAgo: 3),
            // Recent missed call (within 24 h) -> imported AND forwarded to missed-call notice.
            Entry("calllog:102", "+43 664 333", "Clemens", CallDirection.Missed, durationSeconds: 0, hoursAgo: 4),
            // Ancient missed call (3 days ago) -> imported into diary, NOT forwarded to start-page banner.
            Entry("calllog:103", "+43 664 444", "Dora", CallDirection.Missed, durationSeconds: 0, hoursAgo: 72),
        ]);

        var firstImport = await _service.SyncCallHistoryAsync();
        var secondImport = await _service.SyncCallHistoryAsync();

        Assert.Equal(3, firstImport);
        Assert.Equal(0, secondImport);
        Assert.Empty(_notifications.Shown);

        var allRecords = await _db.Calls.GetSinceAsync(Now.UtcDateTime.AddDays(-7));
        Assert.Equal(4, allRecords.Count); // 1 existing tracked + 3 new from calllog
        Assert.Null(await _db.Calls.GetByExternalIdAsync("calllog:100"));
        Assert.NotNull(await _db.Calls.GetByExternalIdAsync("calllog:101"));
        Assert.NotNull(await _db.Calls.GetByExternalIdAsync("calllog:102"));
        Assert.NotNull(await _db.Calls.GetByExternalIdAsync("calllog:103"));

        var updatedContact = await _db.Contacts.GetContactAsync(contact.Id);
        Assert.Equal(Now.UtcDateTime.AddHours(-3), updatedContact?.LastCalledAtUtc);

        var missedTimestamp = Assert.Single(_missedCalls.Recorded);
        Assert.Equal(Now.UtcDateTime.AddHours(-4), missedTimestamp);
    }

    [Fact]
    public async Task SyncCallHistory_DoesNothingWhenDialerRoleIsNotHeld()
    {
        _dialer.IsDefaultDialer = false;
        _callLogSource.IsPermissionGranted = true;
        _callLogSource.Entries.Add(Entry("calllog:1", "+43 664 111", "Anna", CallDirection.Incoming, 90, hoursAgo: 3));

        var imported = await _service.SyncCallHistoryAsync();

        Assert.Equal(0, imported);
        Assert.Equal(0, _callLogSource.ReadCalls);
        Assert.Empty(await _db.Calls.GetSinceAsync(Now.UtcDateTime.AddDays(-7)));
    }

    [Fact]
    public async Task CheckPendingCall_NotifiesForBrandNewCall_AndImportsOlderHistoryWithoutDuplicate()
    {
        _dialer.IsDefaultDialer = true;
        _callLogSource.IsPermissionGranted = true;
        _callLogSource.Entries.AddRange([
            Entry("calllog:200", "+43 664 111", "Anna", CallDirection.Incoming, durationSeconds: 90, hoursAgo: 0.25),
            Entry("calllog:201", "+43 664 222", "Berta", CallDirection.Outgoing, durationSeconds: 180, hoursAgo: 10),
        ]);

        await _service.CheckPendingCallAsync();

        var notified = Assert.Single(_notifications.Shown);
        Assert.Equal("calllog:200", notified.Call.ExternalCallId);
        var allRecords = await _db.Calls.GetSinceAsync(Now.UtcDateTime.AddDays(-2));
        Assert.Equal(2, allRecords.Count);
    }

    [Fact]
    public async Task KioskSettings_PhoneAppIsOptionalNormally_AndMandatoryWhenPinned()
    {
        var settings = new FakeSettingsService();
        var kiosk = new FakeKioskService();
        var dialer = new FakeDefaultDialerService();
        var session = new FakeAdminSession();
        var vm = new KioskSettingsViewModel(settings, kiosk, dialer, session, NullLogger<KioskSettingsViewModel>.Instance, _callLogSource, _service);

        // Normal mode: optional, not required.
        Assert.False(vm.IsDialerRequired);
        Assert.False(vm.NeedsRequiredDialer);
        Assert.True(vm.CanTogglePhoneAppSwitch);

        // Enable pinning ("App beim Öffnen fixieren"): dialer role becomes mandatory.
        vm.StartGroup.Options.Single(o => (bool)o.Value).SelectCommand.Execute(null);
        Assert.True(vm.IsDialerRequired);
        Assert.True(vm.NeedsRequiredDialer);

        // Granting ROLE_DIALER clears NeedsRequiredDialer and locks the switch on while pinned.
        await vm.ChangeDefaultDialerCommand.ExecuteAsync(null);
        Assert.True(vm.IsDefaultDialer);
        Assert.False(vm.NeedsRequiredDialer);
        Assert.False(vm.CanTogglePhoneAppSwitch);
        Assert.True(_callLogSource.IsPermissionGranted);
    }

    [Fact]
    public async Task Setup_PhoneAppIsOptionalInNormalMode_AndMandatoryWhenPinned()
    {
        var settings = new FakeSettingsService();
        var kiosk = new FakeKioskService();
        var dialer = new FakeDefaultDialerService();
        var nav = new FakeNavigation();
        var vm = new SetupViewModel(
            _db.People, settings, kiosk, nav, _time, NullLogger<SetupViewModel>.Instance,
            defaultDialer: dialer, callLogSource: _callLogSource, callLog: _service);

        // Normal mode: optional, off by default.
        vm.HomeScreenCards.Single(c => c.Mode == HomeScreenMode.None).SelectCommand.Execute(null);
        Assert.False(vm.IsDialerRequired);
        Assert.False(vm.UseAsPhoneApp);
        Assert.True(vm.CanToggleUseAsPhoneApp);
        Assert.False(vm.NeedsDialerRole);

        // Caregiver can opt in voluntarily in normal mode.
        vm.UseAsPhoneApp = true;
        Assert.True(vm.NeedsDialerRole);

        // Switching to pinned mode ("App fixieren"): mandatory and locked on.
        vm.UseAsPhoneApp = false;
        vm.HomeScreenCards.Single(c => c.Mode == HomeScreenMode.Kiosk).SelectCommand.Execute(null);
        Assert.True(vm.IsDialerRequired);
        Assert.True(vm.UseAsPhoneApp);
        Assert.False(vm.CanToggleUseAsPhoneApp);
        Assert.True(vm.NeedsDialerRole);

        // Requesting ROLE_DIALER inside setup grants role + requests READ_CALL_LOG.
        await vm.RequestDefaultDialerCommand.ExecuteAsync(null);
        Assert.True(vm.IsDefaultDialer);
        Assert.False(vm.NeedsDialerRole);
        Assert.True(vm.ShowsDialerReady);
        Assert.True(_callLogSource.IsPermissionGranted);
    }

    private static CallLogEntry Entry(string id, string number, string name, CallDirection direction, int durationSeconds, double hoursAgo) =>
        new()
        {
            ExternalCallId = id,
            PhoneNumber = number,
            ContactName = name,
            Direction = direction,
            DurationSeconds = durationSeconds,
            TimestampUtc = Now.UtcDateTime.AddHours(-hoursAgo),
        };

    private sealed class FakeCallLogSource : ICallLogSource
    {
        public bool IsSupported { get; set; } = true;

        public bool IsPermissionGranted { get; set; }

        public bool HasAccess => IsSupported && IsPermissionGranted;

        public int ReadCalls { get; private set; }

        public List<CallLogEntry> Entries { get; } = new();

        public Task<bool> RequestPermissionAsync()
        {
            IsPermissionGranted = true;
            return Task.FromResult(true);
        }

        public Task<IReadOnlyList<CallLogEntry>> ReadRecentCallsAsync(int maxCount, CancellationToken cancellationToken = default)
        {
            ReadCalls++;
            IReadOnlyList<CallLogEntry> result = Entries.OrderByDescending(e => e.TimestampUtc).Take(maxCount).ToList();
            return Task.FromResult(result);
        }
    }

    private sealed class FakeMissedCallNoticeService : IMissedCallNoticeService
    {
        public event EventHandler? Changed
        {
            add { }
            remove { }
        }

        public int Count => Recorded.Count;

        public List<DateTime> Recorded { get; } = new();

        public void RecordMissedCall(DateTime rangAtUtc) => Recorded.Add(rangAtUtc);

        public void RecordOutgoingCall() => Recorded.Clear();

        public void Acknowledge() => Recorded.Clear();
    }
}
