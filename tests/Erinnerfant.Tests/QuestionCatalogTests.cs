using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Verifies the bundled 1,000-question catalog and its service (issue #44).</summary>
public sealed class QuestionCatalogTests
{
    private static readonly string AssetPath = Path.Combine(AppContext.BaseDirectory, "Questions", "question-catalog.json");
    private static readonly Lazy<QuestionCatalog> Catalog = new(() =>
    {
        using var stream = File.OpenRead(AssetPath);
        return QuestionCatalogParser.ParseAsync(stream).GetAwaiter().GetResult();
    });

    private static IReadOnlyList<CatalogQuestion> Questions => Catalog.Value.Questions;

    [Fact]
    public void Catalog_HasExactlyOneThousandQuestions() => Assert.Equal(1000, Questions.Count);

    [Fact]
    public void Ids_AreUniqueAndWellFormed()
    {
        Assert.Equal(Questions.Count, Questions.Select(q => q.Id).Distinct(StringComparer.Ordinal).Count());
        Assert.All(Questions, q => Assert.True(QuestionId.TryParse(q.Id, out _, out _), q.Id));
    }

    [Fact]
    public void Ids_UseOnePrefixPerTopic()
    {
        var prefixes = Questions.GroupBy(q => q.Topic).ToDictionary(g => g.Key, g => g.Select(q => q.Id[..2]).Distinct().ToList());
        Assert.All(prefixes.Values, p => Assert.Single(p));
        Assert.Equal(4, prefixes.Values.Select(p => p[0]).Distinct().Count());
    }

    [Fact]
    public void QuestionTexts_AreUniqueAfterNormalization()
    {
        var normalized = Questions.Select(q => Normalize(q.Question)).ToList();
        Assert.Equal(normalized.Count, normalized.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Texts_ContainNoHtmlEntitiesOrMarkup()
    {
        var entity = new System.Text.RegularExpressions.Regex("&(#\\d+|#x[0-9a-f]+|[a-z]+);|<[a-z/]", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.All(Questions, q =>
        {
            foreach (var text in q.WrongAnswers.Append(q.Question).Append(q.CorrectAnswer))
            {
                Assert.False(entity.IsMatch(text), $"{q.Id}: {text}");
                Assert.Equal(text.Trim(), text);
            }
        });
    }

    [Fact]
    public void EveryQuestion_HasOneCorrectAndThreeDistinctWrongAnswers()
    {
        Assert.All(Questions, q =>
        {
            Assert.False(string.IsNullOrWhiteSpace(q.Question), q.Id);
            Assert.False(string.IsNullOrWhiteSpace(q.CorrectAnswer), q.Id);
            Assert.Equal(3, q.WrongAnswers.Count);
            Assert.All(q.WrongAnswers, a => Assert.False(string.IsNullOrWhiteSpace(a), q.Id));
            var all = q.WrongAnswers.Append(q.CorrectAnswer).Select(Normalize).ToList();
            Assert.Equal(4, all.Distinct(StringComparer.Ordinal).Count());
        });
    }

    [Fact]
    public void Topics_AreAllSubstantiallyPopulated()
    {
        foreach (var topic in Enum.GetValues<QuestionTopic>())
        {
            Assert.True(Questions.Count(q => q.Topic == topic) >= 150, topic.ToString());
        }
    }

    [Fact]
    public void Difficulties_AreBalanced()
    {
        foreach (var difficulty in Enum.GetValues<QuestionDifficulty>())
        {
            var count = Questions.Count(q => q.Difficulty == difficulty);
            Assert.InRange(count, 250, 450);
        }

        foreach (var topic in Enum.GetValues<QuestionTopic>())
        {
            Assert.All(Enum.GetValues<QuestionDifficulty>(), d => Assert.True(Questions.Count(q => q.Topic == topic && q.Difficulty == d) >= 20, $"{topic}/{d}"));
        }
    }

    [Fact]
    public void SourceAndLicense_MatchOnEveryQuestion()
    {
        var expected = new Dictionary<QuestionSource, string>
        {
            [QuestionSource.OpenTriviaDatabase] = "CC-BY-SA-4.0",
            [QuestionSource.Wikidata] = "CC0-1.0",
            [QuestionSource.Curated] = "Erinnerfant"
        };
        Assert.All(Questions, q =>
        {
            Assert.Equal(expected[q.Source], q.License);
            Assert.False(string.IsNullOrWhiteSpace(q.SourceReference), q.Id);
        });
        Assert.All(Questions.Where(q => q.Source == QuestionSource.Wikidata), q => Assert.Matches("^wikidata:Q\\d+ ", q.SourceReference));
        Assert.All(Questions.Where(q => q.Source == QuestionSource.OpenTriviaDatabase), q => Assert.StartsWith("opentdb:", q.SourceReference));
        Assert.All(Enum.GetValues<QuestionSource>(), s => Assert.Contains(Questions, q => q.Source == s));
    }

    [Fact]
    public void Sources_DocumentTheVerifiedLicenses()
    {
        var sources = Catalog.Value.Sources.ToDictionary(s => s.Source);
        Assert.Equal("CC-BY-SA-4.0", sources[QuestionSource.OpenTriviaDatabase].License);
        Assert.Contains("opentdb.com", sources[QuestionSource.OpenTriviaDatabase].Attribution);
        Assert.Equal("CC0-1.0", sources[QuestionSource.Wikidata].License);
        Assert.Equal(3, sources.Count);
    }

    [Fact]
    public void ReservedSlots_AreFreeNonOverlappingAndCoverEveryTopic()
    {
        var slots = Catalog.Value.ReservedSlots;
        Assert.All(Enum.GetValues<QuestionTopic>(), t => Assert.Contains(slots, s => s.Topic == t));
        Assert.Contains(slots, s => s.Topic is null);
        Assert.All(slots, s => Assert.InRange(s.FirstNumber, 1, s.LastNumber));
        Assert.All(slots, s => Assert.InRange(s.LastNumber, s.FirstNumber, QuestionId.MaxNumber));
        Assert.Equal(slots.Count, slots.Select(s => s.Prefix).Distinct().Count());
        Assert.All(Questions, q => Assert.DoesNotContain(slots, s => s.Contains(q.Id)));

        foreach (var slot in slots.Where(s => s.Topic is not null))
        {
            var used = Questions.Where(q => q.Topic == slot.Topic).ToList();
            Assert.All(used, q => Assert.Equal(slot.Prefix, q.Id[..2]));
            Assert.Equal(used.Count + 1, slot.FirstNumber);
        }

        var topicPrefixes = Questions.Select(q => q.Id[..2]).ToHashSet();
        Assert.All(slots.Where(s => s.Topic is null), s => Assert.DoesNotContain(s.Prefix, topicPrefixes));
    }

    [Fact]
    public void Catalog_ExcludesTheDurchgeruetteltQuestions()
    {
        var excluded = ProfileQuestionCatalog.All.Select(q => Normalize(q.QuestionText))
            .Concat(EverydayQuestionCatalog.All.Select(q => Normalize(q.Text)))
            .ToHashSet(StringComparer.Ordinal);
        Assert.All(Questions, q => Assert.False(excluded.Contains(Normalize(q.Question)), $"{q.Id}: {q.Question}"));
    }

    [Fact]
    public void Catalog_AsksNoPersonalProfileQuestions()
    {
        var personal = new System.Text.RegularExpressions.Regex("\\b(dein|deine|deinen|deinem|deiner|du|dich|dir)\\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.All(Questions, q =>
        {
            var text = q.Question.Split("Sprichwort:")[0];
            text = System.Text.RegularExpressions.Regex.Replace(text, "„[^“]*“", string.Empty);
            Assert.False(personal.IsMatch(text), $"{q.Id}: {q.Question}");
        });
    }

    [Fact]
    public async Task Service_FiltersByTopicDifficultyAndSource()
    {
        var service = CreateService();

        var all = await service.GetQuestionsAsync();
        var family = await service.GetQuestionsAsync(topic: QuestionTopic.Family);
        var hardWikidata = await service.GetQuestionsAsync(difficulty: QuestionDifficulty.Hard, source: QuestionSource.Wikidata);
        var easyEveryday = await service.GetQuestionsAsync(QuestionTopic.EverydayLife, QuestionDifficulty.Easy, QuestionSource.Curated);

        Assert.Equal(1000, all.Count);
        Assert.NotEmpty(family);
        Assert.All(family, q => Assert.Equal(QuestionTopic.Family, q.Topic));
        Assert.NotEmpty(hardWikidata);
        Assert.All(hardWikidata, q => Assert.True(q.Difficulty == QuestionDifficulty.Hard && q.Source == QuestionSource.Wikidata));
        Assert.NotEmpty(easyEveryday);
        Assert.Equal(
            Questions.Count(q => q.Topic == QuestionTopic.EverydayLife && q.Difficulty == QuestionDifficulty.Easy && q.Source == QuestionSource.Curated),
            easyEveryday.Count);
    }

    [Fact]
    public async Task Service_FindsByIdAndLoadsOnce()
    {
        var reader = new FileAssetReader();
        var service = new QuestionCatalogService(reader, NullLogger<QuestionCatalogService>.Instance);

        var question = await service.FindAsync("AW-0001");
        var missing = await service.FindAsync("AW-0999");
        await service.GetCatalogAsync();

        Assert.NotNull(question);
        Assert.Null(missing);
        Assert.Equal(1, reader.Opened);
    }

    [Fact]
    public async Task Service_ReturnsAnEmptyCatalogWhenTheAssetFails()
    {
        var service = new QuestionCatalogService(new FailingAssetReader(), NullLogger<QuestionCatalogService>.Instance);

        var catalog = await service.GetCatalogAsync();

        Assert.Same(QuestionCatalog.Empty, catalog);
        Assert.Empty(await service.GetQuestionsAsync(topic: QuestionTopic.Family));
    }

    private static QuestionCatalogService CreateService() => new(new FileAssetReader(), NullLogger<QuestionCatalogService>.Instance);

    private static string Normalize(string text) =>
        string.Join(' ', new string(text.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : ' ').ToArray())
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private sealed class FileAssetReader : IQuestionCatalogAssetReader
    {
        public int Opened { get; private set; }

        public Task<Stream> OpenAsync(CancellationToken cancellationToken = default)
        {
            Opened++;
            return Task.FromResult<Stream>(File.OpenRead(AssetPath));
        }
    }

    private sealed class FailingAssetReader : IQuestionCatalogAssetReader
    {
        public Task<Stream> OpenAsync(CancellationToken cancellationToken = default) => throw new FileNotFoundException("missing");
    }
}
