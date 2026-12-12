using Erinnerfant.Resources;
using Erinnerfant.Services.Kiosk;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public class KioskStatusSnapshotTests
{
    private static readonly DateTime Noon = new(2026, 12, 12, 14, 5, 42);

    [Theory]
    [InlineData(19, false, true)]
    [InlineData(0, false, true)]
    [InlineData(20, false, false)]
    [InlineData(84, false, false)]
    [InlineData(5, true, false)]
    public void IsBatteryLow_BelowTwentyPercentAndNotCharging(int percent, bool charging, bool low)
    {
        var snapshot = Snapshot(battery: percent, charging: charging);

        Assert.Equal(low, snapshot.IsBatteryLow);
    }

    [Fact]
    public void UnknownBattery_IsNeverLow()
    {
        Assert.False(Snapshot(battery: null).IsBatteryLow);
    }

    [Theory]
    [InlineData(KioskRingerMode.Normal, false)]
    [InlineData(KioskRingerMode.Vibrate, true)]
    [InlineData(KioskRingerMode.Silent, true)]
    public void IsMuted_ForSilentAndVibrate(KioskRingerMode ringer, bool muted)
    {
        Assert.Equal(muted, Snapshot(ringer: ringer).IsMuted);
    }

    [Fact]
    public void Create_CutsTheTimeToTheMinuteAndClampsTheBattery()
    {
        var snapshot = KioskStatusSnapshot.Create(Noon, new KioskDeviceStatus(KioskNetworkKind.Wifi, 140, false, KioskRingerMode.Normal));

        Assert.Equal(new DateTime(2026, 12, 12, 14, 5, 0), snapshot.LocalTime);
        Assert.Equal(100, snapshot.BatteryPercent);
    }

    [Fact]
    public void Create_WithinTheSameMinute_IsEqual()
    {
        var device = new KioskDeviceStatus(KioskNetworkKind.Cellular, 50, false, KioskRingerMode.Normal);

        Assert.Equal(KioskStatusSnapshot.Create(Noon, device), KioskStatusSnapshot.Create(Noon.AddSeconds(10), device));
    }

    internal static KioskStatusSnapshot Snapshot(
        KioskNetworkKind network = KioskNetworkKind.Wifi,
        int? battery = 84,
        bool charging = false,
        KioskRingerMode ringer = KioskRingerMode.Normal) =>
        KioskStatusSnapshot.Create(Noon, new KioskDeviceStatus(network, battery, charging, ringer));
}

public class KioskStatusFormatterTests
{
    [Fact]
    public void Time_IsShownAsHoursAndMinutes()
    {
        var presentation = KioskStatusFormatter.Format(KioskStatusSnapshotTests.Snapshot());

        Assert.Equal("14:05", presentation.TimeText);
    }

    [Fact]
    public void EarlyMorning_KeepsTheLeadingZero()
    {
        var snapshot = KioskStatusSnapshot.Create(new DateTime(2026, 12, 12, 7, 3, 0), KioskDeviceStatus.Unknown);

        Assert.Equal("07:03", KioskStatusFormatter.Format(snapshot).TimeText);
    }

    [Theory]
    [InlineData(KioskNetworkKind.Wifi, Icons.NetworkWifi, "WLAN verbunden")]
    [InlineData(KioskNetworkKind.Cellular, Icons.NetworkCellular, "Mobilfunk verbunden")]
    [InlineData(KioskNetworkKind.Other, Icons.NetworkOther, "Netzwerk verbunden")]
    [InlineData(KioskNetworkKind.Offline, Icons.NetworkOffline, "Keine Verbindung")]
    public void Network_ShowsItsGlyphAndDescription(KioskNetworkKind network, string glyph, string description)
    {
        var presentation = KioskStatusFormatter.Format(KioskStatusSnapshotTests.Snapshot(network: network));

        Assert.Equal(glyph, presentation.NetworkGlyph);
        Assert.Contains(description, presentation.Description, StringComparison.Ordinal);
    }

    [Fact]
    public void Battery_ShowsThePercentage()
    {
        var presentation = KioskStatusFormatter.Format(KioskStatusSnapshotTests.Snapshot(battery: 84));

        Assert.Equal("84\u00a0%", presentation.BatteryText);
        Assert.Equal(Icons.Battery, presentation.BatteryGlyph);
        Assert.False(presentation.IsBatteryWarning);
        Assert.Contains("Akku 84 Prozent", presentation.Description, StringComparison.Ordinal);
    }

    [Fact]
    public void ChargingBattery_ShowsTheBoltWithoutWarning()
    {
        var presentation = KioskStatusFormatter.Format(KioskStatusSnapshotTests.Snapshot(battery: 12, charging: true));

        Assert.Equal(Icons.BatteryCharging, presentation.BatteryGlyph);
        Assert.False(presentation.IsBatteryWarning);
        Assert.Contains("wird geladen", presentation.Description, StringComparison.Ordinal);
    }

    [Fact]
    public void LowBattery_Warns()
    {
        var presentation = KioskStatusFormatter.Format(KioskStatusSnapshotTests.Snapshot(battery: 19));

        Assert.Equal(Icons.BatteryLow, presentation.BatteryGlyph);
        Assert.True(presentation.IsBatteryWarning);
        Assert.Contains("Akku fast leer", presentation.Description, StringComparison.Ordinal);
    }

    [Fact]
    public void TwentyPercent_DoesNotWarn()
    {
        var presentation = KioskStatusFormatter.Format(KioskStatusSnapshotTests.Snapshot(battery: 20));

        Assert.False(presentation.IsBatteryWarning);
        Assert.DoesNotContain("fast leer", presentation.Description, StringComparison.Ordinal);
    }

    [Fact]
    public void UnknownBattery_IsLeftOut()
    {
        var presentation = KioskStatusFormatter.Format(KioskStatusSnapshotTests.Snapshot(battery: null));

        Assert.Null(presentation.BatteryText);
        Assert.Null(presentation.BatteryGlyph);
        Assert.DoesNotContain("Akku", presentation.Description, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(KioskRingerMode.Silent, Icons.RingerSilent, "Klingelton stumm")]
    [InlineData(KioskRingerMode.Vibrate, Icons.RingerVibrate, "Klingelton auf Vibration")]
    public void MutedRinger_ShowsTheHint(KioskRingerMode ringer, string glyph, string description)
    {
        var presentation = KioskStatusFormatter.Format(KioskStatusSnapshotTests.Snapshot(ringer: ringer));

        Assert.Equal(glyph, presentation.MuteGlyph);
        Assert.Contains(description, presentation.Description, StringComparison.Ordinal);
    }

    [Fact]
    public void RingingPhone_ShowsNoHint()
    {
        var presentation = KioskStatusFormatter.Format(KioskStatusSnapshotTests.Snapshot());

        Assert.Null(presentation.MuteGlyph);
        Assert.DoesNotContain("Klingelton", presentation.Description, StringComparison.Ordinal);
    }

    [Fact]
    public void Description_ReadsTheWholeBarInOrder()
    {
        var snapshot = KioskStatusSnapshotTests.Snapshot(KioskNetworkKind.Cellular, 15, false, KioskRingerMode.Vibrate);

        Assert.Equal(
            "Statusleiste: 14:05 Uhr, Mobilfunk verbunden, Akku 15 Prozent, Akku fast leer, bitte aufladen, Klingelton auf Vibration",
            KioskStatusFormatter.Describe(snapshot));
    }
}

public class KioskStatusServiceTests
{
    private readonly FakeKioskService _kiosk = new();
    private readonly FakeKioskStatusProvider _provider = new();
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 12, 13, 5, 30, TimeSpan.Zero));

    [Fact]
    public void InactiveKiosk_HidesTheBar()
    {
        var service = CreateService();

        service.Start();

        Assert.False(service.IsVisible);
        Assert.Null(service.Current);
        Assert.Equal(0, _provider.Reads);
    }

    [Fact]
    public void ActiveKiosk_ShowsTheBar()
    {
        _kiosk.LockState = KioskLockState.Pinned;
        var service = CreateService();

        service.Start();

        Assert.True(service.IsVisible);
        Assert.Equal(_time.GetLocalNow().ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture), service.Current!.TimeText);
        Assert.Equal(Icons.NetworkWifi, service.Current.NetworkGlyph);
    }

    [Fact]
    public void LockedKiosk_ShowsTheBar()
    {
        _kiosk.LockState = KioskLockState.Locked;
        var service = CreateService();

        service.Refresh();

        Assert.True(service.IsVisible);
    }

    [Fact]
    public void PinningStartedLater_ShowsTheBarOnTheNextPoll()
    {
        var service = CreateService();
        var changes = Count(service);
        service.Start();

        _kiosk.LockState = KioskLockState.Pinned;
        _time.Advance(KioskStatusService.PollInterval);

        Assert.True(service.IsVisible);
        Assert.Equal(1, changes());
    }

    [Fact]
    public void PinningEnded_HidesTheBarAgain()
    {
        _kiosk.LockState = KioskLockState.Pinned;
        var service = CreateService();
        service.Start();
        var changes = Count(service);

        _kiosk.LockState = KioskLockState.Inactive;
        _time.Advance(KioskStatusService.PollInterval);

        Assert.False(service.IsVisible);
        Assert.Equal(1, changes());
    }

    [Fact]
    public void UnchangedState_RaisesNoChange()
    {
        _kiosk.LockState = KioskLockState.Pinned;
        var service = CreateService();
        service.Start();
        var changes = Count(service);

        _time.Advance(KioskStatusService.PollInterval);
        _time.Advance(KioskStatusService.PollInterval);

        Assert.Equal(0, changes());
    }

    [Fact]
    public void NewMinute_UpdatesTheTime()
    {
        _kiosk.LockState = KioskLockState.Pinned;
        var service = CreateService();
        service.Start();
        var before = service.Current!.TimeText;

        for (var i = 0; i < 15; i++)
        {
            _time.Advance(KioskStatusService.PollInterval);
        }

        Assert.NotEqual(before, service.Current!.TimeText);
    }

    [Fact]
    public void DeviceChange_UpdatesAtOnce()
    {
        _kiosk.LockState = KioskLockState.Pinned;
        var service = CreateService();
        service.Start();

        _provider.Status = _provider.Status with { BatteryPercent = 10 };
        _provider.RaiseChanged();

        Assert.True(service.Current!.IsBatteryWarning);
    }

    [Fact]
    public void Stop_EndsPollingAndMonitoring()
    {
        var service = CreateService();
        service.Start();
        service.Stop();

        _kiosk.LockState = KioskLockState.Pinned;
        _time.Advance(KioskStatusService.PollInterval);
        _provider.RaiseChanged();

        Assert.False(service.IsVisible);
        Assert.False(_provider.IsMonitoring);
    }

    [Fact]
    public void StartTwice_MonitorsOnce()
    {
        var service = CreateService();

        service.Start();
        service.Start();

        Assert.Equal(1, _provider.MonitoringStarts);
    }

    [Fact]
    public void FailingProvider_StillShowsTimeAndOffline()
    {
        _kiosk.LockState = KioskLockState.Pinned;
        _provider.Failure = new InvalidOperationException("boom");
        var service = CreateService();

        service.Start();

        Assert.True(service.IsVisible);
        Assert.Equal(Icons.NetworkOffline, service.Current!.NetworkGlyph);
        Assert.Null(service.Current.BatteryText);
    }

    private KioskStatusService CreateService() =>
        new(_kiosk, _provider, _time, NullLogger<KioskStatusService>.Instance);

    private static Func<int> Count(IKioskStatusService service)
    {
        var count = 0;
        service.Changed += (_, _) => count++;
        return () => count;
    }
}

internal sealed class FakeKioskStatusProvider : IKioskStatusProvider
{
    public event EventHandler? Changed;

    public KioskDeviceStatus Status { get; set; } = new(KioskNetworkKind.Wifi, 84, false, KioskRingerMode.Normal);

    public Exception? Failure { get; set; }

    public int Reads { get; private set; }

    public int MonitoringStarts { get; private set; }

    public bool IsMonitoring { get; private set; }

    public KioskDeviceStatus Read()
    {
        Reads++;
        if (Failure is not null)
        {
            throw Failure;
        }

        return Status;
    }

    public void StartMonitoring()
    {
        MonitoringStarts++;
        IsMonitoring = true;
    }

    public void StopMonitoring() => IsMonitoring = false;

    public void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
