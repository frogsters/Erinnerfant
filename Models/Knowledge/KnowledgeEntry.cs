using SQLite;

namespace Erinnerfant.Models.Knowledge;

/// <summary>
/// One runtime entry of the local knowledge database: something the app learned about the user's life,
/// written and maintained by the module that owns the source object (issue #139).
/// </summary>
public class KnowledgeEntry
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Gets or sets the module that owns and maintains this entry.</summary>
    [Indexed(Name = "IX_Knowledge_Source", Order = 1, Unique = true)]
    public KnowledgeSourceKind Source { get; set; }

    /// <summary>Gets or sets the identifier of the source object, e.g. the event, call, person, place visit or photo.</summary>
    [Indexed(Name = "IX_Knowledge_Source", Order = 2, Unique = true)]
    public Guid SourceEntityId { get; set; }

    /// <summary>Gets or sets what kind of knowledge this entry represents.</summary>
    [Indexed]
    public KnowledgeEntryType Type { get; set; }

    /// <summary>Gets or sets the short human-readable content, e.g. "Mit Anna im Park spazieren".</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>Gets or sets when the described thing happened, in UTC, if known.</summary>
    [Indexed]
    public DateTime? OccurredAtUtc { get; set; }

    /// <summary>Gets or sets when the entry was first written, in UTC.</summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>Gets or sets when the entry was last updated, in UTC.</summary>
    public DateTime UpdatedAtUtc { get; set; }

    /// <summary>Gets or sets when the entry expires and may be removed by the cleanup, in UTC; <c>null</c> if it never expires.</summary>
    [Indexed]
    public DateTime? ExpiresAtUtc { get; set; }

    /// <summary>Gets or sets the flexible context written by the source module as JSON.</summary>
    public string ContextJson { get; set; } = "{}";
}
