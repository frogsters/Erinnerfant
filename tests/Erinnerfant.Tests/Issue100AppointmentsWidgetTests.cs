using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Calendar;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>The optional appointments widget of the start page (issues #100, #29).</summary>
public sealed class Issue100AppointmentsWidgetTests
{
    // Monday, 14 December 2026, 10:00 local time.
    private static readonly DateTime Now = new(2026, 12, 14, 10, 0, 0);

    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero));
    private readonly FakeDashboardWidgetSettingsService _widgets = new(new DashboardWidgetSettings { ShowAppointmentsWidget = true });
    private readonly FakeFeatureFlagService _features = new();
    private readonly FakeSettingsService _settings = new();
    private readonly FakeNavigation _navigation = new();
    private readonly StubWidgetCalendarService _calendar = new();

    // Selection and order

    [Fact]
    public void Rows_ListEveryAppointmentOfTodayAndTheNextThreeAfterwards()
    {
        var appointments = new List<Appointment>
        {
            Timed("Arzt", Now.AddHours(2)),
            Timed("Morgen 1", Now.Date.AddDays(1).AddHours(9)),
            Timed("Morgen 2", Now.Date.AddDays(1).AddHours(10)),
            Timed("Mittwoch", Now.Date.AddDays(2).AddHours(9)),
            Timed("Freitag", Now.Date.AddDays(4).AddHours(9)),
            Timed("Apotheke", Now.AddHours(5))
        };

        var rows = DashboardAppointmentPresentation.BuildRows(appointments, Now, 10);

        Assert.Equal(["Arzt", "Apotheke", "Morgen 1", "Morgen 2", "Mittwoch"], rows.Select(r => r.Title));
    }

    [Fact]
    public void Rows_SortByTimeAndPutAllDayEntriesFirstOnTheirDay()
    {
        var appointments = new List<Appointment>
        {
            Timed("Spät", Now.AddHours(6)),
            Timed("Früh", Now.AddHours(-2)),
            AllDay("Geburtstag", Now.Date),
            Timed("Mitte", Now.AddHours(1))
        };

        var rows = DashboardAppointmentPresentation.BuildRows(appointments, Now, 10);

        Assert.Equal(["Geburtstag", "Früh", "Mitte", "Spät"], rows.Select(r => r.Title));
    }

    [Fact]
    public void Rows_LeaveOutEarlierDays()
    {
        var rows = DashboardAppointmentPresentation.BuildRows([Timed("Gestern", Now.AddDays(-1)), Timed("Heute", Now.AddHours(1))], Now, 10);

        Assert.Equal(["Heute"], rows.Select(r => r.Title));
    }

    [Fact]
    public void Rows_WithoutAppointmentsAreEmpty()
    {
        Assert.Empty(DashboardAppointmentPresentation.BuildRows([], Now, 10));
    }

    [Fact]
    public void Rows_DropTheOldestPastLinesFirstWhenSpaceRunsOut()
    {
        var appointments = Enumerable.Range(1, 6).Select(h => Timed($"Termin {h}", Now.Date.AddHours(h + 3))).ToList();

        var rows = DashboardAppointmentPresentation.BuildRows(appointments, Now, 4);

        // Today at 10:00 the appointments at 4:00 to 9:00 are past, none lies ahead; the latest ones stay.
        Assert.Equal(["Termin 3", "Termin 4", "Termin 5", "Termin 6"], rows.Select(r => r.Title));
    }

    [Fact]
    public void Rows_KeepUpcomingLinesWhenTheyDoNotFit()
    {
        var appointments = Enumerable.Range(1, 6).Select(h => Timed($"Später {h}", Now.AddHours(h))).ToList();

        var rows = DashboardAppointmentPresentation.BuildRows(appointments, Now, 4);

        Assert.Equal(["Später 1", "Später 2", "Später 3", "Später 4"], rows.Select(r => r.Title));
    }

    [Theory]
    [InlineData(TextScale.ExtraSmall, 10)]
    [InlineData(TextScale.Small, 8)]
    [InlineData(TextScale.Normal, 7)]
    [InlineData(TextScale.Large, 5)]
    [InlineData(TextScale.ExtraLarge, 4)]
    public void MaxRows_ShrinkWithTheTextSize(TextScale scale, int expected)
    {
        Assert.Equal(expected, DashboardAppointmentPresentation.MaxRows(scale));
    }

    // Wording

    [Theory]
    [InlineData(25, "in 25 Min.")]
    [InlineData(1, "in 1 Min.")]
    [InlineData(59, "in 59 Min.")]
    [InlineData(60, "in 1 Std.")]
    [InlineData(179, "in 2 Std.")]
    [InlineData(180, "in 3 Std.")]
    [InlineData(-30, "9:30")]
    [InlineData(0, "10:00")]
    public void FormatTime_ShowsTheRemainingTimeOfTodayAndTheStartOnceItHasBegun(int minutesFromNow, string expected)
    {
        var appointment = Timed("Termin", Now.AddMinutes(minutesFromNow));

        Assert.Equal(expected, DashboardAppointmentPresentation.FormatTime(appointment, Now));
    }

    [Fact]
    public void FormatTime_RoundsPartialMinutesUp()
    {
        Assert.Equal("in 1 Min.", DashboardAppointmentPresentation.FormatTime(Timed("Termin", Now.AddSeconds(20)), Now));
    }

    [Theory]
    [InlineData(1, "morgen 9:00")]
    [InlineData(2, "Mi 9:00")]
    [InlineData(6, "So 9:00")]
    [InlineData(7, "21.12. 9:00")]
    [InlineData(40, "23.1. 9:00")]
    public void FormatTime_NamesTheDayOfLaterAppointments(int daysAhead, string expected)
    {
        var appointment = Timed("Termin", Now.Date.AddDays(daysAhead).AddHours(9));

        Assert.Equal(expected, DashboardAppointmentPresentation.FormatTime(appointment, Now));
    }

    [Theory]
    [InlineData(0, "ganztägig")]
    [InlineData(1, "morgen ganztägig")]
    [InlineData(3, "Do ganztägig")]
    public void FormatTime_ShowsAllDayInsteadOfATime(int daysAhead, string expected)
    {
        Assert.Equal(expected, DashboardAppointmentPresentation.FormatTime(AllDay("Feiertag", Now.Date.AddDays(daysAhead)), Now));
    }

    // Strike-through

    [Fact]
    public void Rows_StrikeThroughTodaysAppointmentsThatHaveStarted()
    {
        var rows = DashboardAppointmentPresentation.BuildRows(
            [
                Timed("Vorbei", Now.AddMinutes(-1)),
                Timed("Jetzt", Now),
                Timed("Gleich", Now.AddMinutes(1)),
                AllDay("Ganzer Tag", Now.Date),
                Timed("Morgen", Now.Date.AddDays(1).AddHours(1))
            ],
            Now,
            10);

        Assert.Equal(["Ganzer Tag", "Vorbei", "Jetzt", "Gleich", "Morgen"], rows.Select(r => r.Title));
        Assert.Equal([false, true, true, false, false], rows.Select(r => r.IsPast));
    }

    [Fact]
    public void Rows_DescribeEachLineForTheScreenReader()
    {
        var rows = DashboardAppointmentPresentation.BuildRows([Timed("Vorbei", Now.AddHours(-1)), Timed("Arzt", Now.AddMinutes(25))], Now, 10);

        Assert.Equal("9:00, Vorbei, bereits vorbei", rows[0].AccessibleText);
        Assert.Equal("in 25 Min., Arzt", rows[1].AccessibleText);
    }

    [Fact]
    public void Rows_NameUntitledAppointments()
    {
        var rows = DashboardAppointmentPresentation.BuildRows([Timed("  ", Now.AddHours(1))], Now, 10);

        Assert.Equal("Ohne Titel", rows[0].Title);
    }

    // Flag

    [Fact]
    public void Flag_IsOffByDefaultAndSurvivesStorage()
    {
        Assert.False(new DashboardWidgetSettings().ShowAppointmentsWidget);
        Assert.False(DashboardWidgetSettingsStorage.FromStoredValues(_ => null, NullLogger.Instance).ShowAppointmentsWidget);

        var stored = DashboardWidgetSettingsStorage.ToStoredValues(new DashboardWidgetSettings { ShowAppointmentsWidget = true });
        Assert.True(DashboardWidgetSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance).ShowAppointmentsWidget);
    }

    [Fact]
    public async Task Widget_StaysHiddenWhileTheFlagIsOffAndDoesNotReadTheCalendar()
    {
        _widgets.Save(new DashboardWidgetSettings());
        var widget = Create();

        await widget.LoadCommand.ExecuteAsync(null);

        Assert.False(widget.IsAvailable);
        Assert.Empty(widget.Rows);
        Assert.Equal(0, _calendar.Reads);
    }

    [Fact]
    public async Task Widget_StaysHiddenWhileTheAppointmentsFeatureIsOff()
    {
        _features.Disabled.Add(FeatureNames.Appointments);
        var widget = Create();

        await widget.LoadCommand.ExecuteAsync(null);

        Assert.False(widget.IsAvailable);
        Assert.Equal(0, _calendar.Reads);
    }

    // Loading

    [Fact]
    public async Task Load_ShowsTheLinesAndReadsTheCalendarFromTodayOn()
    {
        var today = Local();
        _calendar.Appointments.Add(Timed("Arzt", today.AddHours(1)));
        var widget = Create();

        await widget.LoadCommand.ExecuteAsync(null);

        Assert.True(widget.IsAvailable);
        Assert.False(widget.HasNoAppointments);
        Assert.Equal(["Arzt"], widget.Rows.Select(r => r.Title));
        Assert.Equal(today.Date, _calendar.LastRange!.Value.From);
        Assert.Equal(today.Date.AddDays(DashboardAppointmentPresentation.LookaheadDays), _calendar.LastRange.Value.To);
    }

    [Fact]
    public async Task Load_WithoutAppointmentsShowsTheEmptyText()
    {
        var widget = Create();

        await widget.LoadCommand.ExecuteAsync(null);

        Assert.True(widget.IsAvailable);
        Assert.True(widget.HasNoAppointments);
        Assert.Empty(widget.Rows);
    }

    [Fact]
    public async Task Load_WhenTheCalendarFailsKeepsRunningWithAMessage()
    {
        _calendar.Failure = new InvalidOperationException("no calendar");
        var widget = Create();

        await widget.LoadCommand.ExecuteAsync(null);

        Assert.True(widget.HasError);
    }

    [Fact]
    public async Task Tap_OpensTheAppointmentList()
    {
        var widget = Create();

        await widget.OpenCommand.ExecuteAsync(null);

        Assert.Equal([Routes.Appointments], _navigation.Visited);
    }

    // Refresh

    [Fact]
    public async Task EveryFullMinute_TheRemainingTimeAndTheStrikeThroughAreRecomputed()
    {
        var today = Local();
        _calendar.Appointments.Add(Timed("Gleich", today.AddMinutes(1)));
        _calendar.Appointments.Add(Timed("Arzt", today.AddMinutes(2)));
        var widget = Create();
        widget.Activate();
        await widget.LoadCommand.ExecuteAsync(null);
        Assert.Equal(["in 1 Min.", "in 2 Min."], widget.Rows.Select(r => r.TimeText));
        var reads = _calendar.Reads;

        _time.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal([true, false], widget.Rows.Select(r => r.IsPast));
        Assert.Equal("in 1 Min.", widget.Rows[1].TimeText);
        Assert.Equal(reads, _calendar.Reads);
    }

    [Fact]
    public async Task AfterMidnight_TheAppointmentsAreReadAgain()
    {
        var widget = Create();
        widget.Activate();
        await widget.LoadCommand.ExecuteAsync(null);
        var reads = _calendar.Reads;

        _time.Advance(TimeSpan.FromHours(24));

        Assert.True(_calendar.Reads > reads);
    }

    [Fact]
    public async Task WhileDeactivated_NothingIsRecomputed()
    {
        _calendar.Appointments.Add(Timed("Arzt", Local().AddMinutes(2)));
        var widget = Create();
        widget.Activate();
        await widget.LoadCommand.ExecuteAsync(null);

        widget.Deactivate();
        _time.Advance(TimeSpan.FromMinutes(3));

        Assert.Equal("in 2 Min.", widget.Rows[0].TimeText);
    }

    [Fact]
    public async Task ReturningToTheStartPage_ReadsTheAppointmentsAgainWithoutRebuildingUnchangedLines()
    {
        _calendar.Appointments.Add(Timed("Arzt", Local().AddHours(2)));
        var widget = Create();
        await widget.LoadCommand.ExecuteAsync(null);
        var first = widget.Rows[0];
        var changes = 0;
        widget.Rows.CollectionChanged += (_, _) => changes++;

        await widget.LoadCommand.ExecuteAsync(null);

        Assert.Equal(first, widget.Rows[0]);
        Assert.Equal(0, changes);
    }

    // Start page markup

    [Fact]
    public void StartPage_ShowsTheWidgetInItsOwnSectionRowWithTheRowsTemplate()
    {
        var page = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Views/MainPage.xaml"));

        Assert.Contains("Grid.Row=\"{Binding SectionLayout.AppointmentsRow}\"", page, StringComparison.Ordinal);
        Assert.Contains("IsVisible=\"{Binding Appointments.IsAvailable}\"", page, StringComparison.Ordinal);
        Assert.Contains("BindableLayout.ItemsSource=\"{Binding Appointments.Rows}\"", page, StringComparison.Ordinal);
        Assert.Contains("Binding=\"{Binding IsPast}\"", page, StringComparison.Ordinal);
        Assert.Contains("Value=\"Strikethrough\"", page, StringComparison.Ordinal);
    }

    [Fact]
    public void StartPage_StartsTheMinuteRefreshWithThePageAndStopsItAgain()
    {
        var model = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Navigation", "MainViewModel.cs"));

        Assert.Contains("Appointments.Activate();", model, StringComparison.Ordinal);
        Assert.Contains("Appointments.Deactivate();", model, StringComparison.Ordinal);
        Assert.Contains("Appointments.LoadCommand.ExecuteAsync(null)", model, StringComparison.Ordinal);
    }

    // Admin switch

    [Fact]
    public async Task AdminSwitch_SavesTheChoicesAtOnceWithoutSavingWhileLoading()
    {
        _widgets.Save(new DashboardWidgetSettings { ShowAppointmentsWidget = true, ShowListsSection = false, ContactFavoritesMigrated = true });
        var saves = _widgets.SaveCount;
        var admin = CreateAdmin();

        await admin.LoadCommand.ExecuteAsync(null);
        Assert.True(admin.ShowAppointmentsWidget);
        Assert.False(admin.ShowListsSection);
        Assert.True(admin.ShowPlacesSection);
        Assert.Equal(saves, _widgets.SaveCount);

        admin.ShowAppointmentsWidget = false;
        admin.ShowListsSection = true;
        admin.ShowPlacesSection = false;

        Assert.False(_widgets.Current.ShowAppointmentsWidget);
        Assert.True(_widgets.Current.ShowListsSection);
        Assert.False(_widgets.Current.ShowPlacesSection);
    }

    [Fact]
    public async Task AdminSwitch_IsOnlyOfferedWhileTheFeatureIsOn()
    {
        _features.Disabled.Add(FeatureNames.Appointments);
        var admin = CreateAdmin();

        await admin.LoadCommand.ExecuteAsync(null);

        Assert.False(admin.IsAppointmentsAvailable);
        Assert.True(admin.IsListsAvailable);
    }

    private DashboardAppointmentsViewModel Create() =>
        new(_calendar, _features, _widgets, _settings, _navigation, new InlineUiDispatcher(), _time, NullLogger<DashboardAppointmentsViewModel>.Instance);

    private DashboardWidgetSettingsViewModel CreateAdmin() =>
        new(
            _widgets,
            new DashboardViewModelTests.StubContactService([], null),
            TestFavorites.WithoutStoredContacts(_widgets),
            new DashboardViewModelTests.StubPlaceService([]),
            _features,
            new FakeAdminSession(),
            NullLogger<DashboardWidgetSettingsViewModel>.Instance);

    private DateTime Local() => _time.GetLocalNow().DateTime;

    private static Appointment Timed(string title, DateTime start) =>
        new() { Id = Guid.NewGuid(), Title = title, DateTime = start };

    private static Appointment AllDay(string title, DateTime day) =>
        new() { Id = Guid.NewGuid(), Title = title, DateTime = day.Date, IsAllDay = true };

    private sealed class StubWidgetCalendarService : ICalendarService
    {
        public List<Appointment> Appointments { get; } = [];

        public Exception? Failure { get; set; }

        public int Reads { get; private set; }

        public (DateTime From, DateTime To)? LastRange { get; private set; }

        public Task<IReadOnlyList<Appointment>> GetUpcomingAppointmentsAsync(DateTime from, int days, CancellationToken cancellationToken = default) =>
            GetAppointmentsAsync(from, from.Date.AddDays(days), cancellationToken);

        public Task<IReadOnlyList<Appointment>> GetAppointmentsAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
        {
            Reads++;
            LastRange = (from, to);
            if (Failure is not null)
            {
                return Task.FromException<IReadOnlyList<Appointment>>(Failure);
            }

            return Task.FromResult<IReadOnlyList<Appointment>>(Appointments.Where(a => a.DateTime >= from && a.DateTime < to).ToList());
        }
    }
}
