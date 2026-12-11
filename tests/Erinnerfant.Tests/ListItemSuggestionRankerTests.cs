using Erinnerfant.Models;
using Erinnerfant.Services.Lists;

namespace Erinnerfant.Tests;

public class ListItemSuggestionRankerTests
{
    private static readonly DateTime Day1 = new(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Day2 = Day1.AddDays(1);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rank_EmptyQuery_ReturnsNothing(string? query)
    {
        var usage = new[] { Use("Milch") };

        Assert.Empty(Rank(usage, query));
    }

    [Fact]
    public void Rank_MatchesCaseInsensitivelyAndIgnoresSurroundingWhitespace()
    {
        var usage = new[] { Use("Milch"), Use("Äpfel"), Use("Brot") };

        Assert.Equal(new[] { "Milch" }, Rank(usage, "  mIL "));
        Assert.Equal(new[] { "Äpfel" }, Rank(usage, "äp"));
    }

    [Fact]
    public void Rank_PutsPrefixBeforeWordStartBeforeSubstring()
    {
        var usage = new[]
        {
            Use("Hafermilch", count: 9),
            Use("Frische Milch", count: 5),
            Use("Milchreis", count: 1)
        };

        Assert.Equal(new[] { "Milchreis", "Frische Milch", "Hafermilch" }, Rank(usage, "milch"));
    }

    [Fact]
    public void Rank_PrefersSameListTypeBeforeFrequency()
    {
        var usage = new[]
        {
            Use("Sonnencreme", ListType.Packing, count: 1),
            Use("Sonnenblumenkerne", ListType.Shopping, count: 7)
        };

        Assert.Equal(new[] { "Sonnencreme", "Sonnenblumenkerne" }, Rank(usage, "sonnen", ListType.Packing));
        Assert.Equal(new[] { "Sonnenblumenkerne", "Sonnencreme" }, Rank(usage, "sonnen", ListType.Shopping));
    }

    [Fact]
    public void Rank_OrdersByFrequencyThenMostRecentUse()
    {
        var usage = new[]
        {
            Use("Brot", count: 2, lastUsed: Day1),
            Use("Brötchen", count: 5, lastUsed: Day1),
            Use("Brokkoli", count: 2, lastUsed: Day2)
        };

        Assert.Equal(new[] { "Brötchen", "Brokkoli", "Brot" }, Rank(usage, "br"));
    }

    [Fact]
    public void Rank_MergesCasingVariantsAndKeepsTheMostCommonCasing()
    {
        var usage = new[]
        {
            Use("milch", count: 1, lastUsed: Day2),
            Use("Milch", count: 3, lastUsed: Day1),
            Use("MILCH", ListType.Packing, count: 1),
            Use("Mehl", count: 3, lastUsed: Day2)
        };

        var result = Rank(usage, "m");

        Assert.Equal(new[] { "Milch", "Mehl" }, result);
    }

    [Fact]
    public void Rank_SumsFrequencyOverCasingVariantsAndListTypes()
    {
        var usage = new[]
        {
            Use("Tee", count: 2),
            Use("tee", ListType.Errands, count: 2),
            Use("Teebeutel", count: 3)
        };

        Assert.Equal(new[] { "Tee", "Teebeutel" }, Rank(usage, "tee"));
    }

    [Fact]
    public void Rank_ExcludesTextsCaseInsensitively()
    {
        var usage = new[] { Use("Milch"), Use("Milchreis") };

        Assert.Equal(new[] { "Milchreis" }, Rank(usage, "mil", excluded: [" MILCH "]));
    }

    [Fact]
    public void Rank_ReturnsAtMostMaxResults()
    {
        var usage = Enumerable.Range(1, 8).Select(i => Use($"Artikel {i}", count: i)).ToArray();

        var result = Rank(usage, "artikel", maxResults: 5);

        Assert.Equal(new[] { "Artikel 8", "Artikel 7", "Artikel 6", "Artikel 5", "Artikel 4" }, result);
    }

    [Fact]
    public void Rank_WithoutMatch_ReturnsNothing()
    {
        Assert.Empty(Rank(new[] { Use("Milch") }, "brot"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Rank_NonPositiveMaxResults_Throws(int maxResults)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Rank(new[] { Use("Milch") }, "m", maxResults: maxResults));
    }

    private static IReadOnlyList<string> Rank(
        IEnumerable<ListItemTextUsage> usage,
        string? query,
        ListType listType = ListType.Shopping,
        string[]? excluded = null,
        int maxResults = 5) =>
        ListItemSuggestionRanker.Rank(usage, listType, query, excluded ?? [], maxResults);

    private static ListItemTextUsage Use(
        string text,
        ListType type = ListType.Shopping,
        int count = 1,
        DateTime? lastUsed = null) =>
        new(text, type, count, lastUsed ?? Day1);
}
