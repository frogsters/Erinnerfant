using System.Text.Json;
using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>Parses the JSON question catalog asset (issue #44) into a <see cref="QuestionCatalog"/>.</summary>
public static class QuestionCatalogParser
{
    /// <summary>The asset name below <c>Resources/Raw</c>.</summary>
    public const string AssetName = "questions/question-catalog.json";

    private static readonly Dictionary<string, QuestionTopic> Topics = new(StringComparer.Ordinal)
    {
        ["Allgemeinwissen"] = QuestionTopic.GeneralKnowledge,
        ["Alltag"] = QuestionTopic.EverydayLife,
        ["Biografie"] = QuestionTopic.Biography,
        ["Familie"] = QuestionTopic.Family
    };

    private static readonly Dictionary<string, QuestionDifficulty> Difficulties = new(StringComparer.Ordinal)
    {
        ["leicht"] = QuestionDifficulty.Easy,
        ["mittel"] = QuestionDifficulty.Medium,
        ["schwer"] = QuestionDifficulty.Hard
    };

    private static readonly Dictionary<string, QuestionSource> Sources = new(StringComparer.Ordinal)
    {
        ["opentdb"] = QuestionSource.OpenTriviaDatabase,
        ["wikidata"] = QuestionSource.Wikidata,
        ["curated"] = QuestionSource.Curated
    };

    /// <summary>Parses the catalog.</summary>
    /// <param name="stream">The JSON stream.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <exception cref="FormatException">The JSON does not match the catalog schema.</exception>
    public static async Task<QuestionCatalog> ParseAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
        var root = document.RootElement;

        var questions = root.GetProperty("questions").EnumerateArray().Select(ParseQuestion).ToList();
        var sources = root.GetProperty("sources").EnumerateArray()
            .Select(s => new QuestionCatalogSourceInfo(
                Map(Sources, Text(s, "key"), "source"),
                Text(s, "name"),
                Text(s, "url"),
                Text(s, "license"),
                Text(s, "attribution")))
            .ToList();
        var slots = root.GetProperty("reservedSlots").EnumerateArray()
            .Select(s => new ReservedQuestionSlot(
                Text(s, "prefix"),
                s.GetProperty("topic").ValueKind == JsonValueKind.Null ? null : Map(Topics, Text(s, "topic"), "topic"),
                s.GetProperty("firstNumber").GetInt32(),
                s.GetProperty("lastNumber").GetInt32(),
                Text(s, "purpose")))
            .ToList();

        return new QuestionCatalog(Text(root, "catalogVersion"), questions, sources, slots);
    }

    private static CatalogQuestion ParseQuestion(JsonElement element) => new(
        Text(element, "id"),
        Map(Topics, Text(element, "topic"), "topic"),
        Map(Difficulties, Text(element, "difficulty"), "difficulty"),
        Text(element, "question"),
        Text(element, "correctAnswer"),
        element.GetProperty("wrongAnswers").EnumerateArray().Select(a => a.GetString() ?? string.Empty).ToList(),
        Map(Sources, Text(element, "source"), "source"),
        Text(element, "license"),
        Text(element, "sourceReference"));

    private static string Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()!
            : throw new FormatException($"Missing text property '{name}' in the question catalog.");

    private static T Map<T>(Dictionary<string, T> map, string key, string kind) =>
        map.TryGetValue(key, out var value) ? value : throw new FormatException($"Unknown {kind} '{key}' in the question catalog.");
}
