using Erinnerfant.Data;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Knowledge;

/// <summary>
/// Default <see cref="IKnowledgeBackfillService"/> syncing existing people, events, calls, places, galleries and profile
/// answers into the knowledge database via <see cref="IKnowledgeWriter"/> (issue #139).
/// </summary>
public sealed class KnowledgeBackfillService : IKnowledgeBackfillService
{
    private readonly IKnowledgeWriter _writer;
    private readonly IKnowledgeStateStore _state;
    private readonly IDatabaseService _database;
    private readonly IPersonRepository _people;
    private readonly ICallRecordRepository _calls;
    private readonly IPlaceRepository _places;
    private readonly IPhotoGalleryRepository _galleries;
    private readonly IProfileAnswerRepository _profileAnswers;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<KnowledgeBackfillService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="KnowledgeBackfillService"/> class.
    /// </summary>
    public KnowledgeBackfillService(
        IKnowledgeWriter writer,
        IKnowledgeStateStore state,
        IDatabaseService database,
        IPersonRepository people,
        ICallRecordRepository calls,
        IPlaceRepository places,
        IPhotoGalleryRepository galleries,
        IProfileAnswerRepository profileAnswers,
        TimeProvider timeProvider,
        ILogger<KnowledgeBackfillService> logger)
    {
        _writer = writer;
        _state = state;
        _database = database;
        _people = people;
        _calls = calls;
        _places = places;
        _galleries = galleries;
        _profileAnswers = profileAnswers;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task RunIfNeededAsync(CancellationToken cancellationToken = default)
    {
        if (_state.IsBackfillCompleted)
        {
            return;
        }

        try
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var cutoff = now.AddMonths(-KnowledgeWriter.EphemeralRetentionMonths);

            var people = await _people.GetPeopleAsync().ConfigureAwait(false);
            var personNames = people.ToDictionary(p => p.Id, p => p.Name);
            foreach (var person in people)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await _writer.WritePersonAsync(person, cancellationToken).ConfigureAwait(false);
            }

            var events = await _database.GetEventsAsync(cutoff.Date, now.Date.AddDays(1)).ConfigureAwait(false);
            foreach (var evt in events)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var name = evt.PersonId.HasValue && personNames.TryGetValue(evt.PersonId.Value, out var n) ? n : null;
                await _writer.WriteEventAsync(evt, name, cancellationToken).ConfigureAwait(false);
            }

            var calls = await _calls.GetSinceAsync(cutoff).ConfigureAwait(false);
            foreach (var call in calls)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var name = call.PersonId.HasValue && personNames.TryGetValue(call.PersonId.Value, out var n) ? n : null;
                await _writer.WriteCallAsync(call, name, cancellationToken).ConfigureAwait(false);
            }

            var placeList = await _places.GetPlacesAsync(includeDismissed: true).ConfigureAwait(false);
            var placeNames = placeList.ToDictionary(p => p.Id, p => p.Name);
            var visits = await _places.GetVisitsAsync(cutoff, now.AddDays(1)).ConfigureAwait(false);
            foreach (var visit in visits)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var placeName = visit.PlaceId.HasValue && placeNames.TryGetValue(visit.PlaceId.Value, out var pn) ? pn : null;
                await _writer.WritePlaceVisitAsync(visit, placeName, cancellationToken).ConfigureAwait(false);
            }

            var galleries = await _galleries.GetGalleriesAsync().ConfigureAwait(false);
            foreach (var gallery in galleries)
            {
                var photos = await _galleries.GetPhotosAsync(gallery.Id).ConfigureAwait(false);
                foreach (var photo in photos)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await _writer.WriteGalleryPhotoAsync(gallery, photo, cancellationToken: cancellationToken).ConfigureAwait(false);
                }
            }

            var answers = await _profileAnswers.GetAllAsync().ConfigureAwait(false);
            foreach (var answer in answers)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var question = ProfileQuestionCatalog.Find(answer.QuestionId);
                await _writer.WriteProfileAnswerAsync(answer, question?.QuestionText, cancellationToken).ConfigureAwait(false);
            }

            _state.IsBackfillCompleted = true;
            _logger.LogInformation("Knowledge database backfill completed");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Knowledge database backfill failed");
        }
    }
}
