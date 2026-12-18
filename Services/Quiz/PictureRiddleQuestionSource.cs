using System.Globalization;
using Erinnerfant.Data;
using Erinnerfant.Models.Galleries;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Galleries;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Fourth <see cref="IQuizQuestionSource"/> (issues #138, #141): builds picture riddle prompts from curated gallery
/// photos that are enabled for games, have been viewed at least <see cref="MinimumViews"/> times in the gallery viewer,
/// and have not been excluded via "Kenne ich nicht".
/// </summary>
public sealed class PictureRiddleQuestionSource : IQuizQuestionSource
{
    private readonly IPhotoGalleryService _galleries;
    private readonly IPhotoViewRepository _photoViews;
    private readonly IPersonRepository _people;
    private readonly IPlaceRepository _places;
    private readonly ILogger<PictureRiddleQuestionSource> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PictureRiddleQuestionSource"/> class.
    /// </summary>
    public PictureRiddleQuestionSource(
        IPhotoGalleryService galleries,
        IPhotoViewRepository photoViews,
        IPersonRepository people,
        IPlaceRepository places,
        ILogger<PictureRiddleQuestionSource> logger,
        int minimumViews = PhotoViewTracker.DefaultMinimumViewsForRiddle)
    {
        _galleries = galleries;
        _photoViews = photoViews;
        _people = people;
        _places = places;
        _logger = logger;
        MinimumViews = Math.Max(1, minimumViews);
    }

    /// <summary>Gets the minimum number of counted gallery views required before a photo is asked about.</summary>
    public int MinimumViews { get; }

    /// <inheritdoc />
    public QuizQuestionSourceKind Kind => QuizQuestionSourceKind.PictureRiddle;

    /// <inheritdoc />
    public async Task<IReadOnlyList<QuizPrompt>> GetPromptsAsync(QuizQuestionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Count <= 0)
        {
            return [];
        }

        try
        {
            var gamePhotos = await _galleries.GetGamePhotosAsync(cancellationToken).ConfigureAwait(false);
            if (gamePhotos.Count == 0)
            {
                return [];
            }

            var viewsByPhoto = (await _photoViews.GetAllAsync(cancellationToken).ConfigureAwait(false))
                .ToDictionary(v => v.PhotoId);
            var eligible = gamePhotos
                .Where(item => viewsByPhoto.TryGetValue(item.Photo.Id, out var rec)
                    && rec.ViewCount >= MinimumViews
                    && !rec.IsExcludedFromRiddle)
                .OrderBy(item => item.Photo.Id)
                .ToList();

            if (eligible.Count == 0)
            {
                return [];
            }

            var allTags = await _galleries.GetAllPhotoTagsAsync(cancellationToken).ConfigureAwait(false);
            var tagsByPhoto = allTags.ToLookup(t => t.PhotoId);
            var knownPeople = (await _people.GetPeopleAsync().ConfigureAwait(false))
                .Select(p => p.Name)
                .Concat(allTags.Where(t => t.Kind == GalleryPhotoTagKind.Person).Select(t => t.Label))
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
            var knownPlaces = (await _places.GetPlacesAsync().ConfigureAwait(false))
                .Select(p => p.Name)
                .Concat(allTags.Where(t => t.Kind == GalleryPhotoTagKind.Place).Select(t => t.Label))
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var galleryTitles = gamePhotos
                .Select(p => p.GalleryTitle)
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Select(t => t.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(t => t, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var captions = gamePhotos
                .Select(p => p.Photo.Caption)
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var random = new DeterministicRandom(request.Seed);
            Shuffle(eligible, random);

            var prompts = new List<QuizPrompt>();
            foreach (var item in eligible)
            {
                if (prompts.Count >= request.Count)
                {
                    break;
                }

                var photoTags = tagsByPhoto[item.Photo.Id].ToList();
                var prompt = BuildPromptForPhoto(item, photoTags, eligible, knownPeople, knownPlaces, galleryTitles, captions, random, prompts.Count);
                if (prompt is not null && prompts.All(p => p.Id != prompt.Id))
                {
                    prompts.Add(prompt);
                }
            }

            return prompts;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Building picture riddle prompts failed");
            return [];
        }
    }

    private static QuizPrompt? BuildPromptForPhoto(
        GalleryPhotoItem item,
        IReadOnlyList<GalleryPhotoTag> photoTags,
        IReadOnlyList<GalleryPhotoItem> eligiblePhotos,
        IReadOnlyList<string> knownPeople,
        IReadOnlyList<string> knownPlaces,
        IReadOnlyList<string> galleryTitles,
        IReadOnlyList<string> captions,
        DeterministicRandom random,
        int index)
    {
        var personTags = photoTags.Where(t => t.Kind == GalleryPhotoTagKind.Person).Select(t => t.Label.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var placeTags = photoTags.Where(t => t.Kind == GalleryPhotoTagKind.Place).Select(t => t.Label.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        // Offer a picture-match ("Welches Bild zeigt …?") on alternating prompts when enough photos exist.
        if (index % 3 == 2 && eligiblePhotos.Count >= 2)
        {
            var match = TryBuildPictureMatchPrompt(item, personTags, placeTags, eligiblePhotos, random);
            if (match is not null)
            {
                return match;
            }
        }

        if (personTags.Count > 0)
        {
            var who = TryBuildTextChoice(
                item,
                "who",
                AppResources.PictureRiddleWhoQuestion,
                personTags[0],
                knownPeople,
                personTags,
                random);
            if (who is not null)
            {
                return who;
            }
        }

        if (placeTags.Count > 0)
        {
            var where = TryBuildTextChoice(
                item,
                "where",
                AppResources.PictureRiddleWhereQuestion,
                placeTags[0],
                knownPlaces,
                placeTags,
                random);
            if (where is not null)
            {
                return where;
            }
        }

        if (!string.IsNullOrWhiteSpace(item.Photo.Caption))
        {
            var cap = TryBuildTextChoice(
                item,
                "caption",
                AppResources.PictureRiddleCaptionQuestion,
                item.Photo.Caption.Trim(),
                captions,
                [item.Photo.Caption.Trim()],
                random);
            if (cap is not null)
            {
                return cap;
            }
        }

        if (!string.IsNullOrWhiteSpace(item.GalleryTitle))
        {
            var gal = TryBuildTextChoice(
                item,
                "gallery",
                AppResources.PictureRiddleGalleryQuestion,
                item.GalleryTitle.Trim(),
                galleryTitles,
                [item.GalleryTitle.Trim()],
                random);
            if (gal is not null)
            {
                return gal;
            }
        }

        if (eligiblePhotos.Count >= 2)
        {
            return TryBuildPictureMatchPrompt(item, personTags, placeTags, eligiblePhotos, random);
        }

        return null;
    }

    private static QuizPrompt? TryBuildTextChoice(
        GalleryPhotoItem item,
        string kindSlug,
        string questionText,
        string correctAnswer,
        IReadOnlyList<string> candidatePool,
        IReadOnlyList<string> excludedAnswers,
        DeterministicRandom random)
    {
        var excluded = new HashSet<string>(excludedAnswers, StringComparer.OrdinalIgnoreCase);
        var distractors = candidatePool
            .Where(c => !excluded.Contains(c))
            .ToList();
        if (distractors.Count == 0)
        {
            return null;
        }

        Shuffle(distractors, random);
        var options = new List<string> { correctAnswer };
        options.AddRange(distractors.Take(3));
        Shuffle(options, random);
        var correctIndex = options.IndexOf(correctAnswer);

        return new QuizPrompt(
            Id: $"picture:{kindSlug}:{item.Photo.Id:N}",
            Kind: QuizPromptKind.PictureChoice,
            Instruction: AppResources.PictureRiddleInstruction,
            Text: questionText,
            Options: options,
            CorrectIndex: correctIndex,
            ImagePath: item.FilePath,
            OptionImagePaths: null,
            PhotoId: item.Photo.Id,
            SupportsDontKnow: true);
    }

    private static QuizPrompt? TryBuildPictureMatchPrompt(
        GalleryPhotoItem target,
        IReadOnlyList<string> personTags,
        IReadOnlyList<string> placeTags,
        IReadOnlyList<GalleryPhotoItem> eligiblePhotos,
        DeterministicRandom random)
    {
        string questionText;
        List<GalleryPhotoItem> distractors;
        if (personTags.Count > 0)
        {
            questionText = string.Format(CultureInfo.CurrentCulture, AppResources.PictureRiddleMatchPersonFormat, personTags[0]);
            distractors = eligiblePhotos.Where(p => p.Photo.Id != target.Photo.Id).ToList();
        }
        else if (placeTags.Count > 0)
        {
            questionText = string.Format(CultureInfo.CurrentCulture, AppResources.PictureRiddleMatchPlaceFormat, placeTags[0]);
            distractors = eligiblePhotos.Where(p => p.Photo.Id != target.Photo.Id).ToList();
        }
        else if (!string.IsNullOrWhiteSpace(target.GalleryTitle))
        {
            questionText = string.Format(CultureInfo.CurrentCulture, AppResources.PictureRiddleMatchGalleryFormat, target.GalleryTitle.Trim());
            distractors = eligiblePhotos
                .Where(p => p.Photo.Id != target.Photo.Id && !string.Equals(p.GalleryTitle, target.GalleryTitle, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
        else
        {
            return null;
        }

        if (distractors.Count == 0)
        {
            return null;
        }

        Shuffle(distractors, random);
        var chosen = new List<GalleryPhotoItem> { target };
        chosen.AddRange(distractors.Take(3));
        Shuffle(chosen, random);

        var correctIndex = chosen.FindIndex(c => c.Photo.Id == target.Photo.Id);
        var labels = chosen.Select((c, i) => $"Bild {i + 1}").ToList();
        var paths = chosen.Select(c => (string?)c.FilePath).ToList();

        return new QuizPrompt(
            Id: $"picture:match:{target.Photo.Id:N}",
            Kind: QuizPromptKind.PictureMatch,
            Instruction: AppResources.PictureRiddleMatchInstruction,
            Text: questionText,
            Options: labels,
            CorrectIndex: correctIndex,
            ImagePath: null,
            OptionImagePaths: paths,
            PhotoId: target.Photo.Id,
            SupportsDontKnow: true);
    }

    private static void Shuffle<T>(IList<T> items, DeterministicRandom random)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
