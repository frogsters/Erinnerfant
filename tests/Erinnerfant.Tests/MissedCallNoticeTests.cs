using Erinnerfant.Services.Apps;
using Erinnerfant.Services.Calls;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

internal sealed class FakeMissedCallNoticeStore : IMissedCallNoticeStore
{
    public MissedCallNoticeState State { get; set; } = MissedCallNoticeState.Empty;

    public MissedCallNoticeState Load() => State;

    public void Save(MissedCallNoticeState state) => State = state;
}

/// <summary>The missed-call hint at the top of the start page (issue #116).</summary>
public sealed class MissedCallNoticeTests
{
    private const string Dialer = "com.google.android.dialer";
    private static readonly DateTimeOffset Start = new(2026, 12, 17, 9, 0, 0, TimeSpan.Zero);

    private readonly FixedTimeProvider _time = new(Start, TimeZoneInfo.Utc);
    private readonly FakeMissedCallNoticeStore _store = new();
    private readonly FakeActiveNotificationSource _notifications = new();

    [Fact]
    public void RecordedMissedCalls_AreCountedAndSurviveARestart()
    {
        var notice = Create();
        notice.RecordMissedCall(Start.UtcDateTime);
        notice.RecordMissedCall(Start.UtcDateTime.AddMinutes(5));

        Assert.Equal(2, notice.Count);
        Assert.Equal(2, Create().Count);
    }

    [Fact]
    public void Acknowledge_AndAnOutgoingCall_ClearTheHint()
    {
        var notice = Create();
        notice.RecordMissedCall(Start.UtcDateTime);
        notice.Acknowledge();
        Assert.Equal(0, notice.Count);

        notice.RecordMissedCall(Start.UtcDateTime.AddMinutes(1));
        notice.RecordOutgoingCall();
        Assert.Equal(0, notice.Count);
    }

    [Fact]
    public void WithoutOwnDetection_TheMissedCallNotificationOfThePhoneAppCounts()
    {
        var notice = Create();

        _notifications.Publish([MissedCall("a", Start.UtcDateTime, number: 3), Other("b")]);

        Assert.Equal(3, notice.Count);
    }

    [Fact]
    public void ANotificationAlreadyThereWhenTheHintWasCleared_DoesNotBringItBack()
    {
        var notice = Create();
        _notifications.Publish([MissedCall("a", Start.UtcDateTime)]);
        _time.Now = Start.AddMinutes(1);

        notice.Acknowledge();
        _notifications.Publish([MissedCall("a", Start.UtcDateTime)]);
        Assert.Equal(0, notice.Count);

        // A new missed call updates the notification of the phone app.
        _notifications.Publish([MissedCall("a", Start.UtcDateTime.AddMinutes(2), number: 2)]);
        Assert.Equal(2, notice.Count);
    }

    [Fact]
    public void WhenThePhoneAppRemovesItsMissedCallNotification_TheHintDisappears()
    {
        var notice = Create();
        notice.RecordMissedCall(Start.UtcDateTime);
        _notifications.Publish([MissedCall("a", Start.UtcDateTime)]);

        _notifications.Publish([Other("b")]);

        Assert.Equal(0, notice.Count);
    }

    [Fact]
    public void ADisconnectedListener_DoesNotClearTheOwnDetection()
    {
        var notice = Create();
        notice.RecordMissedCall(Start.UtcDateTime);
        _notifications.Publish([MissedCall("a", Start.UtcDateTime)]);

        _notifications.Disconnect();

        Assert.Equal(1, notice.Count);
    }

    [Fact]
    public void OngoingNotificationsAndOtherCategories_AreNoMissedCalls()
    {
        var notice = Create();

        _notifications.Publish(
        [
            new ActiveNotification("a", Dialer, Start.UtcDateTime, ActiveNotification.MissedCallCategory, 0, IsOngoing: true, IsGroupSummary: false),
            new ActiveNotification("b", Dialer, Start.UtcDateTime, ActiveNotification.MissedCallCategory, 4, IsOngoing: false, IsGroupSummary: true),
            Other("c")
        ]);

        Assert.Equal(0, notice.Count);
    }

    [Fact]
    public void Storage_RoundTripsTheTimesAndSkipsUnreadableParts()
    {
        DateTime[] times = [Start.UtcDateTime.AddMinutes(3), Start.UtcDateTime];

        var read = MissedCallNoticeStorage.FromStoredValue(MissedCallNoticeStorage.ToStoredValue(times) + ",x,-5");

        Assert.Equal([Start.UtcDateTime, Start.UtcDateTime.AddMinutes(3)], read);
        Assert.Empty(MissedCallNoticeStorage.FromStoredValue(null));
    }

    [Fact]
    public async Task Dashboard_ShowsTheHintWithoutNameOrNumber_AndATapOpensTheCallListAndClearsIt()
    {
        var notice = Create();
        var dialer = new FakeDeviceDialerLauncher();
        var vm = new DashboardMissedCallsViewModel(notice, dialer, new InlineUiDispatcher(), NullLogger<DashboardMissedCallsViewModel>.Instance);
        vm.Activate();
        Assert.False(vm.IsVisible);

        notice.RecordMissedCall(Start.UtcDateTime);
        Assert.True(vm.IsVisible);
        Assert.Equal("Sie haben einen verpassten Anruf", vm.Text);

        notice.RecordMissedCall(Start.UtcDateTime.AddMinutes(1));
        Assert.Equal("Sie haben 2 verpasste Anrufe", vm.Text);

        await vm.OpenCommand.ExecuteAsync(null);

        Assert.Equal(1, dialer.CallHistoryOpened);
        Assert.False(vm.IsVisible);
        vm.Deactivate();
    }

    [Fact]
    public async Task Dashboard_ClearsTheHintAlsoWhenNoPhoneAppOpens()
    {
        var notice = Create();
        notice.RecordMissedCall(Start.UtcDateTime);
        var vm = new DashboardMissedCallsViewModel(
            notice, new FakeDeviceDialerLauncher { Result = false }, new InlineUiDispatcher(), NullLogger<DashboardMissedCallsViewModel>.Instance);
        vm.Activate();

        await vm.OpenCommand.ExecuteAsync(null);

        Assert.Equal(0, notice.Count);
        Assert.False(vm.IsVisible);
    }

    private static ActiveNotification MissedCall(string key, DateTime postedAtUtc, int number = 0) =>
        new(key, Dialer, postedAtUtc, ActiveNotification.MissedCallCategory, number, IsOngoing: false, IsGroupSummary: false);

    private static ActiveNotification Other(string key) =>
        new(key, "com.whatsapp", Start.UtcDateTime, "msg", 1, IsOngoing: false, IsGroupSummary: false);

    private MissedCallNoticeService Create() =>
        new(_store, _notifications, _time, NullLogger<MissedCallNoticeService>.Instance);
}
