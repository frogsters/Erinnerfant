using Erinnerfant.Models;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Diary;
using static Erinnerfant.Tests.DiaryEntries;

namespace Erinnerfant.Tests;

public sealed class DiaryGapPolicyTests
{
    private static readonly DateOnly Today = new(2026, 12, 12);

    [Fact]
    public void NoEntries_HaveNoKnownGap() =>
        Assert.Null(DiaryGapPolicy.GetDaysWithoutEntry([], Today));

    [Fact]
    public void ANoteToday_MeansZeroDays() =>
        Assert.Equal(0, DiaryGapPolicy.GetDaysWithoutEntry([Note(Today), Note(Today.AddDays(-9))], Today));

    [Fact]
    public void TheNewestNote_DecidesTheDayCount()
    {
        var entries = new[] { Note(Today.AddDays(-9)), Note(Today.AddDays(-4)), Note(Today.AddDays(-20)) };

        Assert.Equal(4, DiaryGapPolicy.GetDaysWithoutEntry(entries, Today));
    }

    [Fact]
    public void OnlyTypedOrSpokenNotes_CountAsDiaryEntries()
    {
        var entries = new[]
        {
            Create(DataPoolSourceKind.Appointment, Today, "Arzt", 10),
            Create(DataPoolSourceKind.Call, Today, "Anna", 11),
            Create(DataPoolSourceKind.Event, Today, "Milch", 12) with { EventSource = EventSource.List },
            Create(DataPoolSourceKind.Event, Today, "Gespräch", 13) with { EventSource = EventSource.CallLog },
            Note(Today.AddDays(-6), EventSource.Voice)
        };

        Assert.Equal(6, DiaryGapPolicy.GetDaysWithoutEntry(entries, Today));
    }

    [Fact]
    public void NotesInTheFuture_AreIgnored() =>
        Assert.Null(DiaryGapPolicy.GetDaysWithoutEntry([Note(Today.AddDays(2))], Today));

    [Theory]
    [InlineData(null, false)]
    [InlineData(0, false)]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(10, true)]
    public void AGap_StartsAtThreeDays(int? days, bool expected) =>
        Assert.Equal(expected, DiaryGapPolicy.IsGap(days));

    [Theory]
    [InlineData(null, true)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(7, true)]
    public void TheGentleHint_FitsUntilTheDayHasANote(int? days, bool expected) =>
        Assert.Equal(expected, DiaryGapPolicy.NeedsGentleHint(days));

    private static DataPoolEntry Note(DateOnly day, EventSource source = EventSource.Manual) =>
        Create(DataPoolSourceKind.Event, day, "Blumen gegossen", 9) with { EventSource = source };
}
