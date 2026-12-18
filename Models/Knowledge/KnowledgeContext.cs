using System.Text.Json;
using System.Text.Json.Serialization;

namespace Erinnerfant.Models.Knowledge;

/// <summary>
/// Typed representation of the flexible JSON context stored in <see cref="KnowledgeEntry.ContextJson"/> (issue #139).
/// </summary>
public sealed record KnowledgeContext
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>Gets or sets the optional id of a related person or contact.</summary>
    public Guid? PersonId { get; init; }

    /// <summary>Gets or sets the primary person name, if applicable.</summary>
    public string? PersonName { get; init; }

    /// <summary>Gets or sets the person names tagged on a photo or involved in an entry.</summary>
    public IReadOnlyList<string>? PersonNames { get; init; }

    /// <summary>Gets or sets the relationship to the primary user, e.g. "Tochter".</summary>
    public string? Relationship { get; init; }

    /// <summary>Gets or sets the optional id of a related place.</summary>
    public Guid? PlaceId { get; init; }

    /// <summary>Gets or sets the primary place name, if applicable.</summary>
    public string? PlaceName { get; init; }

    /// <summary>Gets or sets the place names tagged on a photo.</summary>
    public IReadOnlyList<string>? PlaceNames { get; init; }

    /// <summary>Gets or sets the optional gallery id for photo entries.</summary>
    public Guid? GalleryId { get; init; }

    /// <summary>Gets or sets the display title of the gallery for photo entries.</summary>
    public string? GalleryTitle { get; init; }

    /// <summary>Gets or sets an optional mood hint associated with the entry.</summary>
    public string? Mood { get; init; }

    /// <summary>Gets or sets the profile question id for profile fact entries.</summary>
    public string? QuestionId { get; init; }

    /// <summary>Gets or sets the profile question text for profile fact entries.</summary>
    public string? QuestionText { get; init; }

    /// <summary>Serializes this context to a compact JSON string.</summary>
    public string ToJson() => JsonSerializer.Serialize(this, SerializerOptions);

    /// <summary>Deserializes <paramref name="json"/>, returning an empty context on blank or invalid input.</summary>
    public static KnowledgeContext FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new KnowledgeContext();
        }

        try
        {
            return JsonSerializer.Deserialize<KnowledgeContext>(json, SerializerOptions) ?? new KnowledgeContext();
        }
        catch (JsonException)
        {
            return new KnowledgeContext();
        }
    }
}
