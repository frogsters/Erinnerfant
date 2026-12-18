using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Settings;
using Erinnerfant.Models.Galleries;
using Erinnerfant.Models.Knowledge;
using Erinnerfant.Models.Quiz;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Knowledge;

/// <summary>
/// Default <see cref="IKnowledgeWriter"/> mapping domain entities to <see cref="KnowledgeEntry"/> records (issue #139).
/// Diary and call entries expire after 12 months; people, profile facts, place visits and gallery photos stay until deleted.
/// </summary>
public sealed class KnowledgeWriter : IKnowledgeWriter
{
    /// <summary>Retention period for diary and call knowledge entries (agreed in issue #138).</summary>
    public const int EphemeralRetentionMonths = 12;

    private readonly IKnowledgeRepository _repository;
    private readonly TimeProvider _timeProvider;
    private readonly ISettingsService _settings;
    private readonly ILogger<KnowledgeWriter> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="KnowledgeWriter"/> class.
    /// </summary>
    public KnowledgeWriter(
        IKnowledgeRepository repository,
        TimeProvider timeProvider,
        ISettingsService settings,
        ILogger<KnowledgeWriter> logger)
    {
        _repository = repository;
        _timeProvider = timeProvider;
        _settings = settings;
        _logger = logger;
    }

    private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    /// <inheritdoc />
    public async Task WriteEventAsync(Event evt, string? personName = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(evt);
        if (evt.IsExcludedFromScoring || string.IsNullOrWhiteSpace(evt.Title))
        {
            await RemoveAsync(KnowledgeSourceKind.Diary, evt.Id, cancellationToken).ConfigureAwait(false);
            return;
        }

        var occurredAt = EnsureUtc(evt.LoggedAtUtc ?? evt.Date);
        var now = UtcNow;
        var context = new KnowledgeContext
        {
            PersonId = evt.PersonId,
            PersonName = NormalizeOptional(personName)
        };

        await SafeUpsertAsync(new KnowledgeEntry
        {
            Source = KnowledgeSourceKind.Diary,
            SourceEntityId = evt.Id,
            Type = KnowledgeEntryType.Event,
            Content = evt.Title.Trim(),
            OccurredAtUtc = occurredAt,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            ExpiresAtUtc = occurredAt.AddMonths(EphemeralRetentionMonths),
            ContextJson = context.ToJson()
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task WriteCallAsync(CallRecord call, string? personName = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(call);
        var displayName = NormalizeOptional(personName) ?? NormalizeOptional(call.ContactName);
        if (call.IsExcludedFromScoring || displayName is null || call.Direction == CallDirection.Blocked || CallRules.IsShortConversation(call, _settings.Current.ShortCallSeconds))
        {
            await RemoveAsync(KnowledgeSourceKind.Calls, call.Id, cancellationToken).ConfigureAwait(false);
            return;
        }

        var occurredAt = EnsureUtc(call.TimestampUtc);
        var now = UtcNow;
        var context = new KnowledgeContext
        {
            PersonId = call.PersonId,
            PersonName = displayName
        };

        await SafeUpsertAsync(new KnowledgeEntry
        {
            Source = KnowledgeSourceKind.Calls,
            SourceEntityId = call.Id,
            Type = KnowledgeEntryType.Call,
            Content = $"Telefonat mit {displayName}",
            OccurredAtUtc = occurredAt,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            ExpiresAtUtc = occurredAt.AddMonths(EphemeralRetentionMonths),
            ContextJson = context.ToJson()
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task WritePersonAsync(Person person, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(person);
        var name = NormalizeOptional(person.Name);
        if (name is null)
        {
            await RemoveAsync(KnowledgeSourceKind.People, person.Id, cancellationToken).ConfigureAwait(false);
            return;
        }

        var relationship = NormalizeOptional(person.Relationship);
        var content = relationship is null ? name : $"{name} ({relationship})";
        var now = UtcNow;
        var context = new KnowledgeContext
        {
            PersonId = person.Id,
            PersonName = name,
            Relationship = relationship
        };

        await SafeUpsertAsync(new KnowledgeEntry
        {
            Source = KnowledgeSourceKind.People,
            SourceEntityId = person.Id,
            Type = KnowledgeEntryType.Person,
            Content = content,
            OccurredAtUtc = null,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            ExpiresAtUtc = null,
            ContextJson = context.ToJson()
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task WritePlaceVisitAsync(PlaceVisit visit, string? placeName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(visit);
        var name = NormalizeOptional(placeName);
        if (visit.IsExcludedFromScoring || name is null)
        {
            await RemoveAsync(KnowledgeSourceKind.Places, visit.Id, cancellationToken).ConfigureAwait(false);
            return;
        }

        var occurredAt = EnsureUtc(visit.ArrivedAtUtc);
        var now = UtcNow;
        var context = new KnowledgeContext
        {
            PlaceId = visit.PlaceId,
            PlaceName = name
        };

        await SafeUpsertAsync(new KnowledgeEntry
        {
            Source = KnowledgeSourceKind.Places,
            SourceEntityId = visit.Id,
            Type = KnowledgeEntryType.PlaceVisit,
            Content = $"Besuch bei {name}",
            OccurredAtUtc = occurredAt,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            ExpiresAtUtc = null,
            ContextJson = context.ToJson()
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task WriteGalleryPhotoAsync(
        PhotoGallery gallery,
        GalleryPhoto photo,
        IReadOnlyList<string>? personNames = null,
        IReadOnlyList<string>? placeNames = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(gallery);
        ArgumentNullException.ThrowIfNull(photo);
        if (!gallery.IsEnabledForGames)
        {
            await RemoveAsync(KnowledgeSourceKind.Galleries, photo.Id, cancellationToken).ConfigureAwait(false);
            return;
        }

        var cleanPeople = CleanList(personNames);
        var cleanPlaces = CleanList(placeNames);
        var caption = NormalizeOptional(photo.Caption);
        var galleryTitle = NormalizeOptional(gallery.Title);
        var content = caption
            ?? (cleanPeople.Count > 0 ? string.Join(", ", cleanPeople) : null)
            ?? (cleanPlaces.Count > 0 ? string.Join(", ", cleanPlaces) : null)
            ?? galleryTitle
            ?? string.Empty;

        if (string.IsNullOrWhiteSpace(content))
        {
            await RemoveAsync(KnowledgeSourceKind.Galleries, photo.Id, cancellationToken).ConfigureAwait(false);
            return;
        }

        var now = UtcNow;
        var context = new KnowledgeContext
        {
            GalleryId = gallery.Id,
            GalleryTitle = galleryTitle,
            PersonNames = cleanPeople.Count > 0 ? cleanPeople : null,
            PlaceNames = cleanPlaces.Count > 0 ? cleanPlaces : null
        };

        await SafeUpsertAsync(new KnowledgeEntry
        {
            Source = KnowledgeSourceKind.Galleries,
            SourceEntityId = photo.Id,
            Type = KnowledgeEntryType.Photo,
            Content = content,
            OccurredAtUtc = EnsureUtc(photo.AddedAtUtc),
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            ExpiresAtUtc = null,
            ContextJson = context.ToJson()
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task WriteProfileAnswerAsync(ProfileAnswerRecord record, string? questionText = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        var answer = NormalizeOptional(record.Answer);
        if (answer is null)
        {
            await RemoveAsync(KnowledgeSourceKind.Profile, record.Id, cancellationToken).ConfigureAwait(false);
            return;
        }

        var now = UtcNow;
        var context = new KnowledgeContext
        {
            QuestionId = NormalizeOptional(record.QuestionId),
            QuestionText = NormalizeOptional(questionText)
        };

        await SafeUpsertAsync(new KnowledgeEntry
        {
            Source = KnowledgeSourceKind.Profile,
            SourceEntityId = record.Id,
            Type = KnowledgeEntryType.ProfileFact,
            Content = answer,
            OccurredAtUtc = EnsureUtc(record.AnsweredAtUtc),
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            ExpiresAtUtc = null,
            ContextJson = context.ToJson()
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task RemoveAsync(KnowledgeSourceKind source, Guid sourceEntityId, CancellationToken cancellationToken = default)
    {
        try
        {
            await _repository.DeleteBySourceAsync(source, sourceEntityId, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Removing knowledge entry {Source}/{EntityId} failed", source, sourceEntityId);
        }
    }

    /// <inheritdoc />
    public async Task RemoveSourceAsync(KnowledgeSourceKind source, CancellationToken cancellationToken = default)
    {
        try
        {
            await _repository.DeleteBySourceAsync(source, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Removing knowledge entries for source {Source} failed", source);
        }
    }

    private async Task SafeUpsertAsync(KnowledgeEntry entry, CancellationToken cancellationToken)
    {
        try
        {
            await _repository.UpsertAsync(entry, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Writing knowledge entry {Source}/{EntityId} failed", entry.Source, entry.SourceEntityId);
        }
    }

    private static DateTime EnsureUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static List<string> CleanList(IReadOnlyList<string>? values) =>
        values is null
            ? []
            : values.Where(v => !string.IsNullOrWhiteSpace(v))
                .Select(v => v.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
}
