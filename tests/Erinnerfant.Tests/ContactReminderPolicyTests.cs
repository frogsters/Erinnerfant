using Erinnerfant.Models;
using Erinnerfant.Services.Contacts;

namespace Erinnerfant.Tests;

public sealed class ContactReminderPolicyTests
{
    private static readonly DateTime Now = new(2026, 12, 11, 10, 0, 0, DateTimeKind.Utc);

    private static readonly string[] PressureWords = ["musst", "sofort", "dringend", "endlich", "schon wieder", "vergessen", "!"];

    [Fact]
    public void Cadence_IsShorterForCloserContacts()
    {
        Assert.True(ContactReminderPolicy.GetCadence(ContactImportance.Heart) < ContactReminderPolicy.GetCadence(ContactImportance.Star));
        Assert.True(ContactReminderPolicy.GetCadence(ContactImportance.Star) < ContactReminderPolicy.GetCadence(ContactImportance.Unmarked));
    }

    [Fact]
    public void SameTimeSinceTheLastCall_IsDueForAHeartButNotForAStarOrUnmarked()
    {
        var lastCall = Now.AddDays(-10);

        Assert.NotNull(ContactReminderPolicy.GetOverdueRatio(Contact(ContactImportance.Heart, lastCall), Now));
        Assert.Null(ContactReminderPolicy.GetOverdueRatio(Contact(ContactImportance.Star, lastCall), Now));
        Assert.Null(ContactReminderPolicy.GetOverdueRatio(Contact(ContactImportance.Unmarked, lastCall), Now));
    }

    [Fact]
    public void InactiveOrUngroupedContacts_AreNeverDue()
    {
        var inactive = Contact(ContactImportance.Heart, Now.AddDays(-100));
        inactive.IsActive = false;
        var ungrouped = Contact(ContactImportance.Heart, Now.AddDays(-100));
        ungrouped.Group = null;

        Assert.Null(ContactReminderPolicy.GetOverdueRatio(inactive, Now));
        Assert.Null(ContactReminderPolicy.GetOverdueRatio(ungrouped, Now));
        Assert.Empty(ContactReminderPolicy.SelectDue([inactive, ungrouped], Now));
    }

    [Fact]
    public void NeverCalledContact_IsDueOneCadenceAfterTheImport()
    {
        var contact = Contact(ContactImportance.Star, lastCall: null);
        contact.CreatedAtUtc = Now.AddDays(-13);
        Assert.Null(ContactReminderPolicy.GetOverdueRatio(contact, Now));

        contact.CreatedAtUtc = Now.AddDays(-14);
        Assert.NotNull(ContactReminderPolicy.GetOverdueRatio(contact, Now));
    }

    [Fact]
    public void SelectDue_OrdersByHowFarOverdueThenByImportance()
    {
        var heart = Contact(ContactImportance.Heart, Now.AddDays(-14), "Mama");
        var star = Contact(ContactImportance.Star, Now.AddDays(-28), "Anna");
        var unmarked = Contact(ContactImportance.Unmarked, Now.AddDays(-84), "Bernd");
        var recentHeart = Contact(ContactImportance.Heart, Now.AddDays(-1), "Papa");

        var due = ContactReminderPolicy.SelectDue([star, recentHeart, unmarked, heart], Now);

        Assert.Equal(new[] { "Bernd", "Mama", "Anna" }, due.Select(c => c.DisplayName));
    }

    [Theory]
    [InlineData(7, "einer Woche")]
    [InlineData(13, "einer Woche")]
    [InlineData(14, "zwei Wochen")]
    [InlineData(21, "drei Wochen")]
    [InlineData(27, "drei Wochen")]
    [InlineData(28, "einem Monat")]
    [InlineData(60, "zwei Monaten")]
    [InlineData(90, "längerer Zeit")]
    [InlineData(400, "längerer Zeit")]
    public void TimeSinceTheLastCall_IsDescribedInWords(int days, string expected)
    {
        Assert.Equal(expected, ContactReminderPolicy.DescribeTimeSince(TimeSpan.FromDays(days)));
    }

    [Fact]
    public void Text_MatchesTheGentleWordingOfTheIssue()
    {
        var text = ContactReminderPolicy.GetText(Contact(ContactImportance.Heart, Now.AddDays(-22), "Mama"), Now);

        Assert.Equal("Du hast Mama seit drei Wochen nicht angerufen. Ruf doch mal wieder an.", text);
    }

    [Theory]
    [InlineData(ContactImportance.Unmarked, 30)]
    [InlineData(ContactImportance.Star, 15)]
    [InlineData(ContactImportance.Heart, 8)]
    [InlineData(ContactImportance.Heart, 365)]
    [InlineData(ContactImportance.Heart, null)]
    public void Text_HasNoNumbersRatingsOrPressure(ContactImportance importance, int? daysSinceLastCall)
    {
        var contact = Contact(importance, daysSinceLastCall is { } days ? Now.AddDays(-days) : null, "Mama");
        contact.CreatedAtUtc = Now.AddDays(-60);

        var text = ContactReminderPolicy.GetText(contact, Now);

        Assert.Contains("Mama", text);
        Assert.DoesNotContain(text, char.IsDigit);
        Assert.DoesNotContain("Stern", text);
        Assert.DoesNotContain("Herz", text);
        Assert.All(PressureWords, word => Assert.DoesNotContain(word, text, StringComparison.OrdinalIgnoreCase));
    }

    private static SocialContact Contact(ContactImportance importance, DateTime? lastCall, string name = "Mama") => new()
    {
        Id = Guid.NewGuid(),
        DeviceContactId = name,
        DisplayName = name,
        Group = ContactGroup.Family,
        Importance = importance,
        LastCalledAtUtc = lastCall,
        CreatedAtUtc = Now.AddDays(-365),
        UpdatedAtUtc = Now.AddDays(-365)
    };
}
