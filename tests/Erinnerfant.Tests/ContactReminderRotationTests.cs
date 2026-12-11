using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Proactive;

namespace Erinnerfant.Tests;

/// <summary>Rotation with a random factor and text variation of the contact reminders (issue #22).</summary>
public class ContactReminderRotationTests
{
    private static readonly ContactReminder Anna = new(Guid.NewGuid(), "Anna", "Du hast Anna seit drei Wochen nicht angerufen.", OverdueRatio: 1.5);
    private static readonly ContactReminder Ben = new(Guid.NewGuid(), "Ben", "Du hast Ben seit drei Wochen nicht angerufen.", OverdueRatio: 1.5);
    private static readonly ContactReminder Clara = new(Guid.NewGuid(), "Clara", "Du hast Clara seit drei Wochen nicht angerufen.", OverdueRatio: 1.5);

    [Fact]
    public void Order_FollowsTheRandomFactor()
    {
        var first = ContactReminderRotation.Order([Anna, Ben, Clara], new Dictionary<Guid, int>(), new FixedRandomProvider(0.9, 0.1, 0.5));
        var second = ContactReminderRotation.Order([Anna, Ben, Clara], new Dictionary<Guid, int>(), new FixedRandomProvider(0.1, 0.9, 0.5));

        Assert.Equal(new[] { "Ben", "Clara", "Anna" }, first.Select(r => r.DisplayName));
        Assert.Equal(new[] { "Anna", "Clara", "Ben" }, second.Select(r => r.DisplayName));
    }

    [Fact]
    public void Order_PrefersContactsNotSuggestedLately()
    {
        var recent = new Dictionary<Guid, int> { [Anna.ContactId] = 3 };

        var order = ContactReminderRotation.Order([Anna, Ben], recent, new FixedRandomProvider(0.5));

        Assert.Equal(new[] { "Ben", "Anna" }, order.Select(r => r.DisplayName));
    }

    [Fact]
    public void Order_PrefersMoreOverdueContactsOnEqualChance()
    {
        var overdue = Ben with { OverdueRatio = 4 };

        var order = ContactReminderRotation.Order([Anna, overdue], new Dictionary<Guid, int>(), new FixedRandomProvider(0.5));

        Assert.Equal(new[] { "Ben", "Anna" }, order.Select(r => r.DisplayName));
    }

    [Fact]
    public void Order_OverManyRuns_SuggestsEveryDueContactFirstSometimes()
    {
        var random = new SystemRandomProvider();
        var firsts = Enumerable.Range(0, 300)
            .Select(_ => ContactReminderRotation.Order([Anna, Ben, Clara], new Dictionary<Guid, int>(), random)[0].DisplayName)
            .ToHashSet();

        Assert.Equal(3, firsts.Count);
    }

    [Fact]
    public void Text_OfAFirstSuggestion_IsTheDefaultText()
    {
        Assert.Equal(Anna.Text, ContactReminderRotation.GetText(Anna, previousSuggestions: 0, duePoolSize: 1));
    }

    [Fact]
    public void Text_InASmallPool_AlternatesWithSchonWieder()
    {
        var texts = Enumerable.Range(1, 3).Select(n => ContactReminderRotation.GetText(Anna, n, duePoolSize: 2)).ToList();

        Assert.Equal(string.Format(AppResources.ContactReminderAgainFormat, "Anna"), texts[0]);
        Assert.Equal(string.Format(AppResources.ContactReminderAgainAltFormat, "Anna"), texts[1]);
        Assert.Equal(Anna.Text, texts[2]);
        Assert.Contains("schon wieder", texts[0], StringComparison.Ordinal);
        Assert.Contains("schon wieder", texts[1], StringComparison.Ordinal);
    }

    [Fact]
    public void Text_InALargePool_KeepsTheDefaultText()
    {
        Assert.Equal(Anna.Text, ContactReminderRotation.GetText(Anna, previousSuggestions: 1, duePoolSize: ContactReminderRotation.SmallPoolSize + 1));
    }
}
