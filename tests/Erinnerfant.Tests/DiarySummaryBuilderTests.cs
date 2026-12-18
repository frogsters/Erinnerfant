using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Diary;
using static Erinnerfant.Tests.DiaryEntries;

namespace Erinnerfant.Tests;

public sealed class DiarySummaryBuilderTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    private readonly DiarySummaryBuilder _builder = new();

    [Fact]
    public void EmptyToday_GetsAWarmMessage()
    {
        var summary = _builder.Build(Today, Today, []);

        Assert.True(summary.IsEmpty);
        Assert.Equal(AppResources.DiarySummaryEmptyToday, summary.Text);
        Assert.Equal(Today, summary.Day);
    }

    [Fact]
    public void EmptyPastDay_GetsItsOwnCalmMessage()
    {
        var summary = _builder.Build(Today.AddDays(-3), Today, []);

        Assert.Equal(AppResources.DiarySummaryEmptyDay, summary.Text);
    }

    [Fact]
    public void SingleEntry_IsNamedWithoutCounting()
    {
        var summary = _builder.Build(Today, Today, [Create(DataPoolSourceKind.Event, Today, "Blumen gegossen", 9)]);

        Assert.Equal("„Blumen gegossen“.", summary.Text);
        Assert.Equal(1, summary.EntryCount);
    }

    [Fact]
    public void FewEntries_AreAllNamedInChronologicalOrder()
    {
        var entries = new[]
        {
            Create(DataPoolSourceKind.Call, Today, "Anna", 16, direction: CallDirection.Incoming),
            Create(DataPoolSourceKind.Appointment, Today, "Arzt", 10, 30)
        };

        var summary = _builder.Build(Today, Today, entries);

        Assert.Equal("Termin „Arzt“ um 10:30 Uhr und Anna hat angerufen.", summary.Text);
    }

    [Fact]
    public void ManyEntries_AreCountedByTypeAndTheMostImportantNamed()
    {
        var entries = new[]
        {
            Create(DataPoolSourceKind.Event, Today, "Blumen gegossen", 8),
            Create(DataPoolSourceKind.Event, Today, "Zeitung gelesen", 9),
            Create(DataPoolSourceKind.Appointment, Today, "Arzt", 10),
            Create(DataPoolSourceKind.Call, Today, "Anna", 11, direction: CallDirection.Outgoing),
            Create(DataPoolSourceKind.Call, Today, "Ben", 12, direction: CallDirection.Incoming),
            Create(DataPoolSourceKind.Place, Today, "Apotheke", 13),
            Create(DataPoolSourceKind.Place, Today, "Opel", 14, isVehicleTrip: true)
        };

        var summary = _builder.Build(Today, Today, entries);

        Assert.Equal(
            "Ein Termin, 2 Einträge, 2 Anrufe, ein Ortsbesuch und eine Fahrt, darunter „Blumen gegossen“, Termin „Arzt“ um 10:00 Uhr und du hast Anna angerufen.",
            summary.Text);
        Assert.Equal(7, summary.EntryCount);
    }

    [Fact]
    public void Highlights_NameOneEntryPerTypeBeforeASecondOfTheSameType()
    {
        var entries = new[]
        {
            Create(DataPoolSourceKind.Appointment, Today, "Friseur", 9),
            Create(DataPoolSourceKind.Appointment, Today, "Arzt", 10),
            Create(DataPoolSourceKind.Appointment, Today, "Fußpflege", 11),
            Create(DataPoolSourceKind.Place, Today, "Park", 15)
        };

        var summary = _builder.Build(Today, Today, entries);

        Assert.Contains("Park besucht", summary.Text, StringComparison.Ordinal);
        Assert.Contains("„Friseur“", summary.Text, StringComparison.Ordinal);
        Assert.Contains("„Arzt“", summary.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Fußpflege", summary.Text, StringComparison.Ordinal);
        Assert.StartsWith("3 Termine und ein Ortsbesuch, darunter", summary.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Highlights_PreferHeldCallsAndTheLongestStay()
    {
        var entries = new[]
        {
            Create(DataPoolSourceKind.Call, Today, "Clara", 8, direction: CallDirection.Missed),
            Create(DataPoolSourceKind.Call, Today, "Dora", 9, direction: CallDirection.Incoming),
            Create(DataPoolSourceKind.Call, Today, "Emil", 9, 30, direction: CallDirection.Missed),
            Create(DataPoolSourceKind.Place, Today, "Bäckerei", 10) with { Duration = TimeSpan.FromMinutes(10) },
            Create(DataPoolSourceKind.Place, Today, "Tochter", 14) with { Duration = TimeSpan.FromHours(3) }
        };

        var summary = _builder.Build(Today, Today, entries);

        // The held call and the longest stay come first, then the earliest missed call; the short stay is left out.
        Assert.Equal(
            "3 Anrufe und 2 Ortsbesuche, darunter Clara hat angerufen, Dora hat angerufen und Tochter besucht.",
            summary.Text);
    }

    [Fact]
    public void NeverNamesMoreThanThreeEntries()
    {
        var entries = Enumerable.Range(8, 10).Select(hour => Create(DataPoolSourceKind.Event, Today, $"Eintrag {hour}", hour)).ToList();

        var summary = _builder.Build(Today, Today, entries);

        Assert.Equal("10 Einträge, darunter „Eintrag 8“, „Eintrag 9“ und „Eintrag 10“.", summary.Text);
        Assert.Equal(3, DiarySummaryBuilder.MaxHighlights);
    }

    [Theory]
    [InlineData(CallDirection.Incoming, "Eva hat angerufen")]
    [InlineData(CallDirection.Outgoing, "Du hast Eva angerufen")]
    [InlineData(CallDirection.Missed, "Eva hat angerufen")]
    [InlineData(CallDirection.Unknown, "Telefonat mit Eva")]
    public void Calls_AreNamedByTheirDirection(CallDirection direction, string expected)
    {
        var summary = _builder.Build(Today, Today, [Create(DataPoolSourceKind.Call, Today, "Eva", 10, direction: direction)]);

        Assert.Equal(expected + ".", summary.Text);
    }

    [Fact]
    public void AppointmentsWithoutTime_AndTrips_UseTheirOwnTemplates()
    {
        var entries = new[]
        {
            Create(DataPoolSourceKind.Appointment, Today, "Geburtstag Oma", 0, hasTimeOfDay: false),
            Create(DataPoolSourceKind.Place, Today, "Opel", 10, isVehicleTrip: true)
        };

        var summary = _builder.Build(Today, Today, entries);

        Assert.Equal("Termin „Geburtstag Oma“ und Fahrt mit Opel.", summary.Text);
    }

    [Fact]
    public void ContactsAndEntriesOfOtherDays_AreIgnored()
    {
        var entries = new[]
        {
            Create(DataPoolSourceKind.Contact, Today, "Anna", 10),
            Create(DataPoolSourceKind.Event, Today.AddDays(-1), "Gestern", 10)
        };

        var summary = _builder.Build(Today, Today, entries);

        Assert.True(summary.IsEmpty);
    }

    [Fact]
    public void LongTitles_AreShortenedAtAWordBoundary()
    {
        var title = "Mit der ganzen Familie im großen Gasthaus am See zu Mittag gegessen";

        var shortened = DiarySummaryBuilder.Shorten(title);

        Assert.True(shortened.Length <= DiarySummaryBuilder.MaxTitleLength);
        Assert.EndsWith("…", shortened, StringComparison.Ordinal);
        Assert.StartsWith(shortened[..^1], title, StringComparison.Ordinal);
        Assert.Equal(' ', title[shortened.Length - 1]);
    }

    [Fact]
    public void ShortTitles_AreKeptTrimmed()
    {
        Assert.Equal("Arzt", DiarySummaryBuilder.Shorten("  Arzt "));
    }

    [Fact]
    public void Summary_IsOneSentence()
    {
        var entries = Enumerable.Range(8, 6).Select(hour => Create(DataPoolSourceKind.Appointment, Today, $"Termin {hour}", hour)).ToList();

        var text = _builder.Build(Today, Today, entries).Text;

        Assert.EndsWith(".", text, StringComparison.Ordinal);
        Assert.Single(text, c => c == '.');
        Assert.True(char.IsUpper(text[0]) || char.IsDigit(text[0]));
    }

    [Fact]
    public void Calls_WriteDuInLowerCaseInsideTheSentence()
    {
        var entries = new[]
        {
            Create(DataPoolSourceKind.Call, Today, "Elisabeth", 9, direction: CallDirection.Incoming),
            Create(DataPoolSourceKind.Call, Today, "Anna", 11, direction: CallDirection.Outgoing) with { Duration = TimeSpan.FromMinutes(5) },
            Create(DataPoolSourceKind.Call, Today, "Ben", 12, direction: CallDirection.Outgoing) with { Duration = TimeSpan.Zero }
        };

        var summary = _builder.Build(Today, Today, entries);

        Assert.Equal("Elisabeth hat angerufen, du hast Anna angerufen und du hast Ben angerufen, aber nicht erreicht.", summary.Text);
    }

    [Fact]
    public void Calls_KeepDuCapitalAtTheSentenceStart()
    {
        var entries = new[]
        {
            Create(DataPoolSourceKind.Call, Today, "Anna", 11, direction: CallDirection.Outgoing) with { Duration = TimeSpan.FromMinutes(5) }
        };

        Assert.Equal("Du hast Anna angerufen.", _builder.Build(Today, Today, entries).Text);
    }
}
