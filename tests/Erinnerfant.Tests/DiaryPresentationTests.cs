using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.DataPool;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Tests;

public sealed class DiaryPresentationTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);
    private static readonly DateTime Afternoon = new(2026, 12, 11, 14, 5, 0);

    [Theory]
    [InlineData(0, "DiaryToday")]
    [InlineData(1, "DiaryYesterday")]
    [InlineData(2, "DiaryDayBeforeYesterday")]
    public void GetDayHeadline_NamesTheRecentDays(int daysAgo, string resource)
    {
        Assert.Equal(AppResources.ResourceManager.GetString(resource), DiaryPresentation.GetDayHeadline(Today.AddDays(-daysAgo), Today));
    }

    [Fact]
    public void GetDayHeadline_CountsOlderDays()
    {
        Assert.Equal(string.Format(AppResources.DiaryDaysAgoFormat, 12), DiaryPresentation.GetDayHeadline(Today.AddDays(-12), Today));
    }

    [Fact]
    public void CreateEntry_Event_ShowsTimeTitleAndTheIconOfItsSource()
    {
        var entry = DiaryPresentation.CreateEntry(Entry(DataPoolSourceKind.Event, "Einkauf: Milch erledigt") with { EventSource = EventSource.List });

        Assert.Equal("14:05", entry.TimeText);
        Assert.Equal("Einkauf: Milch erledigt", entry.Text);
        Assert.Equal(Icons.Lists, entry.Glyph);
        Assert.False(entry.HasDetail);
        Assert.Equal("14:05 Uhr, Einkauf: Milch erledigt", entry.AccessibleText);
    }

    [Fact]
    public void CreateEntry_EventWithoutTimeOfDay_ShowsNoTime()
    {
        var entry = DiaryPresentation.CreateEntry(Entry(DataPoolSourceKind.Event, "Altes Ereignis") with { HasTimeOfDay = false });

        Assert.False(entry.HasTime);
        Assert.Equal(Icons.LogEvent, entry.Glyph);
        Assert.Equal("Altes Ereignis", entry.AccessibleText);
    }

    [Fact]
    public void CreateEntry_Appointment_ShowsItsLocation()
    {
        var entry = DiaryPresentation.CreateEntry(Entry(DataPoolSourceKind.Appointment, "Arzt") with { Detail = "Ordination Dr. Huber" });

        Assert.Equal(Icons.Appointments, entry.Glyph);
        Assert.Equal("Ordination Dr. Huber", entry.Detail);
        Assert.Equal("14:05 Uhr, Arzt, Ordination Dr. Huber", entry.AccessibleText);
    }

    [Fact]
    public void CreateEntry_PlaceStay_ShowsTheNameAndUntilWhen()
    {
        var entry = DiaryPresentation.CreateEntry(Entry(DataPoolSourceKind.Place, "Billa") with { Duration = TimeSpan.FromMinutes(25), PlaceIcon = PlaceIcon.Shop });

        Assert.Equal("Billa", entry.Text);
        Assert.Equal(string.Format(AppResources.DiaryUntilFormat, Afternoon.AddMinutes(25)), entry.Detail);
        Assert.Equal(Icons.Shop, entry.Glyph);
    }

    [Fact]
    public void CreateEntry_VehicleTrip_IsShownAsATrip()
    {
        var entry = DiaryPresentation.CreateEntry(Entry(DataPoolSourceKind.Place, "Auto") with { IsVehicleTrip = true });

        Assert.Equal(string.Format(AppResources.DiaryVehicleTripFormat, "Auto"), entry.Text);
        Assert.Equal(Icons.Car, entry.Glyph);
        Assert.False(entry.HasDetail);
    }

    [Theory]
    [InlineData(CallDirection.Incoming, "DiaryCallIncomingFormat")]
    [InlineData(CallDirection.Outgoing, "DiaryCallOutgoingFormat")]
    [InlineData(CallDirection.Missed, "DiaryCallMissedFormat")]
    [InlineData(CallDirection.Unknown, "DiaryCallOtherFormat")]
    public void CreateEntry_Call_DescribesTheDirection(CallDirection direction, string resource)
    {
        var entry = DiaryPresentation.CreateEntry(Entry(DataPoolSourceKind.Call, "Mama") with { CallDirection = direction });

        Assert.Equal(string.Format(AppResources.ResourceManager.GetString(resource)!, "Mama"), entry.Text);
    }

    [Fact]
    public void CreateEntry_CallWithNote_ShowsTheNoteAndTheTalkTime()
    {
        var entry = DiaryPresentation.CreateEntry(Entry(DataPoolSourceKind.Call, "Mama") with
        {
            CallDirection = CallDirection.Outgoing,
            Detail = "Telefonat mit Mama: Essen am Sonntag",
            Duration = TimeSpan.FromMinutes(3)
        });

        Assert.Equal("Telefonat mit Mama: Essen am Sonntag", entry.Text);
        Assert.Equal(string.Format(AppResources.CallDurationMinutesFormat, 3), entry.Detail);
        Assert.Equal(Icons.CallOutgoing, entry.Glyph);
    }

    private static DataPoolEntry Entry(DataPoolSourceKind kind, string title) => new()
    {
        Kind = kind,
        SourceEntityId = Guid.NewGuid(),
        TimestampUtc = Afternoon,
        LocalTime = Afternoon,
        Title = title
    };
}
