using System.Xml.Linq;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Clock;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Issue #106: a tap on the start page clock opens the own clock, where the senior sets alarms himself.
/// </summary>
public sealed class Issue106ClockTests : IAsyncDisposable
{
    private static readonly TimeZoneInfo Vienna = QuizTestData.Vienna;

    private readonly TestDatabase _db = new();
    private readonly FakeAlarmScheduler _scheduler = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 12, 17, 5, 0, 0, TimeSpan.Zero), Vienna);
    private readonly AlarmService _alarms;
    private readonly FakeNavigation _navigation = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeKioskService _kiosk = new();
    private readonly FakeAlarmPermissions _permissions = new();
    private readonly FakeSystemClockMonitor _systemClock = new();

    public Issue106ClockTests()
    {
        _alarms = new AlarmService(_db.Alarms, _scheduler, _time, NullLogger<AlarmService>.Instance);
    }

    public async ValueTask DisposeAsync()
    {
        _alarms.Dispose();
        await _db.DisposeAsync();
    }

    // ---- Texts ----

    [Theory]
    [InlineData(AlarmWeekdays.None, "Einmal")]
    [InlineData(AlarmWeekdays.Daily, "Täglich")]
    [InlineData(AlarmWeekdays.Workdays, "Montag bis Freitag")]
    [InlineData(AlarmWeekdays.Saturday | AlarmWeekdays.Sunday, "Am Wochenende")]
    [InlineData(AlarmWeekdays.Sunday | AlarmWeekdays.Monday | AlarmWeekdays.Wednesday, "Mo, Mi, So")]
    public void Repeat_IsDescribedInPlainGerman(AlarmWeekdays weekdays, string expected) =>
        Assert.Equal(expected, ClockPresentation.FormatRepeat(weekdays));

    // ---- Clock page ----

    [Fact]
    public async Task ClockPage_ShowsTheTimeAndTheAlarms_AndFollowsTheSystemClock()
    {
        await _alarms.SaveAsync(null, 9, 0, AlarmWeekdays.None);
        await _alarms.SaveAsync(null, 6, 30, AlarmWeekdays.Daily);
        var vm = CreateClock();

        await vm.ActivateAsync();

        Assert.Equal("06:00", vm.TimeText);
        Assert.Equal(new[] { "06:30", "09:00" }, vm.Alarms.Select(a => a.TimeText));
        Assert.Equal("Täglich", vm.Alarms[0].RepeatText);
        Assert.False(vm.HasNoAlarms);

        _time.Now = _time.Now.AddMinutes(1);
        _systemClock.Raise();
        Assert.Equal("06:01", vm.TimeText);

        vm.Deactivate();
        Assert.Equal(0, _systemClock.SubscriberCount);
    }

    [Fact]
    public async Task ClockPage_Switch_TurnsTheAlarmOff()
    {
        var alarm = await _alarms.SaveAsync(null, 7, 0, AlarmWeekdays.None);
        var vm = CreateClock();
        await vm.ActivateAsync();

        vm.Alarms[0].IsEnabled = false;

        Assert.True(await WaitUntilAsync(async () => !(await _alarms.GetAlarmAsync(alarm.Id))!.IsEnabled));
        Assert.Null(_scheduler.ScheduledAt);
    }

    [Fact]
    public async Task ClockPage_AddAndTap_OpenTheEditor()
    {
        var alarm = await _alarms.SaveAsync(null, 7, 0, AlarmWeekdays.None);
        var vm = CreateClock();
        await vm.ActivateAsync();

        await vm.AddAlarmCommand.ExecuteAsync(null);
        await vm.Alarms[0].EditCommand.ExecuteAsync(null);

        Assert.Equal(Routes.AlarmEdit, _navigation.Pushed[0].Route);
        Assert.Null(_navigation.Pushed[0].Parameters);
        Assert.Equal(alarm.Id, _navigation.Pushed[1].Parameters![AlarmEditViewModel.AlarmIdParameter]);
    }

    [Fact]
    public async Task ClockPage_MissingPermission_ShowsTheHint_AndOpensTheSettings()
    {
        _permissions.Status = new AlarmPermissionStatus(CanRingExactly: false, CanShowFullScreen: true, CanNotify: true);
        var vm = CreateClock();
        await vm.ActivateAsync();

        await vm.AllowAlarmsCommand.ExecuteAsync(null);

        Assert.True(vm.ShowPermissionHint);
        Assert.Equal(1, _permissions.Opened);
    }

    [Fact]
    public async Task ClockPage_InKioskMode_ExplainsInsteadOfOpeningTheSettings()
    {
        _permissions.Status = new AlarmPermissionStatus(CanRingExactly: false, CanShowFullScreen: true, CanNotify: true);
        _kiosk.LockState = KioskLockState.Pinned;
        var vm = CreateClock();

        await vm.AllowAlarmsCommand.ExecuteAsync(null);

        Assert.Equal(0, _permissions.Opened);
        Assert.Equal(AppResources.ClockAlarmPermissionKioskTitle, Assert.Single(_dialogs.Alerts).Title);
    }

    // ---- Alarm editor ----

    [Theory]
    [InlineData(0, 5, 55)]
    [InlineData(7, 10, 5)]
    [InlineData(55, 0, 50)]
    public void Editor_MinuteButtons_StepByFive(int start, int up, int down)
    {
        var vm = CreateEditor();
        vm.Minute = start;
        vm.MinuteUpCommand.Execute(null);
        Assert.Equal(up, vm.Minute);

        vm.Minute = start;
        vm.MinuteDownCommand.Execute(null);
        Assert.Equal(down, vm.Minute);
    }

    [Fact]
    public void Editor_HourButtons_WrapAroundMidnight()
    {
        var vm = CreateEditor();
        vm.Hour = 23;
        vm.HourUpCommand.Execute(null);
        Assert.Equal(0, vm.Hour);

        vm.HourDownCommand.Execute(null);
        Assert.Equal(23, vm.Hour);
    }

    [Fact]
    public async Task Editor_NewAlarm_SavesTimeAndWeekdays_AndGoesBack()
    {
        var vm = CreateEditor();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.HourDownCommand.Execute(null);
        vm.MinuteUpCommand.Execute(null);
        vm.Weekdays[0].ToggleCommand.Execute(null);
        vm.Weekdays[2].ToggleCommand.Execute(null);

        await vm.SaveCommand.ExecuteAsync(null);

        var alarm = Assert.Single(await _alarms.GetAlarmsAsync());
        Assert.Equal((6, 5, AlarmWeekdays.Monday | AlarmWeekdays.Wednesday), (alarm.Hour, alarm.Minute, alarm.Weekdays));
        Assert.Equal("Mo, Mi", vm.RepeatText);
        Assert.Equal(1, _navigation.BackCount);
        Assert.False(vm.IsExisting);
    }

    [Fact]
    public async Task Editor_ExistingAlarm_IsLoaded_AndChangedInPlace()
    {
        var alarm = await _alarms.SaveAsync(null, 8, 15, AlarmWeekdays.Saturday);
        var vm = CreateEditor();
        vm.Initialize(alarm.Id);

        await vm.LoadCommand.ExecuteAsync(null);
        Assert.True(vm.IsExisting);
        Assert.Equal(AppResources.AlarmEditTitleExisting, vm.Title);
        Assert.Equal(("08", "15"), (vm.HourText, vm.MinuteText));
        Assert.True(vm.Weekdays.Single(d => d.Day == DayOfWeek.Saturday).IsSelected);

        vm.HourUpCommand.Execute(null);
        await vm.SaveCommand.ExecuteAsync(null);

        var stored = Assert.Single(await _alarms.GetAlarmsAsync());
        Assert.Equal((alarm.Id, 9), (stored.Id, stored.Hour));
    }

    [Fact]
    public async Task Editor_Delete_AsksFirst()
    {
        var alarm = await _alarms.SaveAsync(null, 7, 0, AlarmWeekdays.None);
        var vm = CreateEditor();
        vm.Initialize(alarm.Id);
        await vm.LoadCommand.ExecuteAsync(null);

        _dialogs.ConfirmResult = false;
        await vm.DeleteCommand.ExecuteAsync(null);
        Assert.Single(await _alarms.GetAlarmsAsync());

        _dialogs.ConfirmResult = true;
        await vm.DeleteCommand.ExecuteAsync(null);
        Assert.Empty(await _alarms.GetAlarmsAsync());
        Assert.Equal(1, _navigation.BackCount);
    }

    // ---- Markup ----

    [Theory]
    [InlineData("DashboardClock")]
    [InlineData("DashboardCompactClock")]
    public void StartPageClock_OpensTheOwnClock(string name)
    {
        var label = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", "MainPage.xaml")).Root!
            .Descendants()
            .Single(e => (string?)e.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2009/xaml")) == name);

        var tap = label.Descendants().Single(e => e.Name.LocalName == "TapGestureRecognizer");
        Assert.Equal("{Binding OpenClockCommand}", (string?)tap.Attribute("Command"));
    }

    [Fact]
    public void ClockRoutes_AreRegistered()
    {
        var shell = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Shell", "AppShell.xaml.cs"));

        Assert.Contains("Routing.RegisterRoute(Routes.Clock, typeof(ClockPage));", shell, StringComparison.Ordinal);
        Assert.Contains("Routing.RegisterRoute(Routes.AlarmEdit, typeof(AlarmEditPage));", shell, StringComparison.Ordinal);
    }

    // The switch saves in the background.
    private static async Task<bool> WaitUntilAsync(Func<Task<bool>> condition)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (await condition())
            {
                return true;
            }

            await Task.Delay(20);
        }

        return false;
    }

    private ClockViewModel CreateClock() => new(
        _alarms,
        _permissions,
        _systemClock,
        _time,
        _navigation,
        _dialogs,
        _kiosk,
        new InlineUiDispatcher(),
        NullLogger<ClockViewModel>.Instance);

    private AlarmEditViewModel CreateEditor() => new(_alarms, _navigation, _dialogs, NullLogger<AlarmEditViewModel>.Instance);

    private sealed class FakeAlarmPermissions : IAlarmPermissionService
    {
        public AlarmPermissionStatus Status { get; set; } = AlarmPermissionStatus.Granted;

        public int Opened { get; private set; }

        public AlarmPermissionStatus GetStatus() => Status;

        public void OpenSettings() => Opened++;
    }
}
