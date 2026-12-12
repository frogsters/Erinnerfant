using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Diary;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Builds the entries of one diary day: calls carry their notes, trips name their start, photos taken during an entry
/// become its preview and the remaining photos form tiles by <see cref="DiaryPhotoGrouper"/>.
/// </summary>
public static class DiaryTimelineBuilder
{
    /// <summary>Callbacks of the built entries.</summary>
    /// <param name="CallBack">Calls the other party of a call back.</param>
    /// <param name="OpenPhotos">Opens the fullscreen view on photos at an index.</param>
    public sealed record Actions(Func<DiaryEntryViewModel, Task>? CallBack, Action<IReadOnlyList<DiaryPhotoViewModel>, int> OpenPhotos);

    /// <summary>The built entries and all photos that need a preview.</summary>
    /// <param name="Entries">The entries in chronological order.</param>
    /// <param name="Photos">Every photo of the entries and tiles.</param>
    public sealed record Result(IReadOnlyList<DiaryEntryViewModel> Entries, IReadOnlyList<DiaryPhotoViewModel> Photos);

    /// <summary>Builds the entries of one day for <paramref name="filter"/>; <see cref="DiaryFilter.Photos"/> is built by <see cref="BuildPhotoTiles"/>.</summary>
    /// <param name="entries">The data pool entries of the day in chronological order.</param>
    /// <param name="photos">The photos of the day.</param>
    /// <param name="filter">The selected filter.</param>
    /// <param name="actions">The callbacks of the entries.</param>
    public static Result BuildDay(IReadOnlyList<DataPoolEntry> entries, IReadOnlyList<DiaryPhoto> photos, DiaryFilter filter, Actions actions)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(photos);
        ArgumentNullException.ThrowIfNull(actions);

        var callIds = entries.Where(e => e.Kind == DataPoolSourceKind.Call).Select(e => e.SourceEntityId).ToHashSet();
        var notes = entries
            .Where(e => e.EventSource == EventSource.CallLog && e.RelatedCallId is { } id && callIds.Contains(id))
            .GroupBy(e => e.RelatedCallId!.Value)
            .ToDictionary(g => g.Key, g => string.Join(Environment.NewLine, g.Select(e => e.Title)));
        var unusedPhotos = photos.OrderBy(p => p.LocalTime).ToList();
        var allPhotos = new List<DiaryPhotoViewModel>();
        var result = new List<DiaryEntryViewModel>();
        string? lastStay = null;

        foreach (var entry in entries)
        {
            var kind = DiaryFilters.GetKind(entry);
            var start = lastStay;
            if (entry.Kind == DataPoolSourceKind.Place && !entry.IsVehicleTrip)
            {
                lastStay = entry.Title;
            }

            // Call notes are shown inside their call.
            if (entry.EventSource == EventSource.CallLog && entry.RelatedCallId is { } callId && callIds.Contains(callId))
            {
                continue;
            }

            if (!DiaryFilters.Shows(filter, kind))
            {
                continue;
            }

            var photo = TakePhotoDuring(entry, unusedPhotos);
            DiaryPhotoTileViewModel? preview = null;
            if (photo is not null)
            {
                var photoViewModel = new DiaryPhotoViewModel(photo.Source, photo.LocalTime);
                allPhotos.Add(photoViewModel);
                preview = new DiaryPhotoTileViewModel(string.Empty, [photoViewModel], 0, actions.OpenPhotos);
            }

            result.Add(CreateEntry(entry, kind, start, notes.GetValueOrDefault(entry.SourceEntityId), preview, actions.CallBack));
        }

        if (filter == DiaryFilter.All && unusedPhotos.Count > 0)
        {
            var tiles = BuildPhotoTiles(DiaryPhotoGrouper.Group(unusedPhotos), actions.OpenPhotos);
            allPhotos.AddRange(tiles.Photos);
            result = result.Concat(tiles.Entries).OrderBy(e => e.SortTime).ToList();
        }

        return new Result(result, allPhotos);
    }

    /// <summary>Builds the photo tiles of a grouping.</summary>
    public static Result BuildPhotoTiles(DiaryPhotoGrouping grouping, Action<IReadOnlyList<DiaryPhotoViewModel>, int> openPhotos)
    {
        ArgumentNullException.ThrowIfNull(grouping);
        var photos = new List<DiaryPhotoViewModel>();
        var entries = new List<DiaryEntryViewModel>();
        foreach (var group in grouping.Groups)
        {
            var groupPhotos = group.Photos.Select(p => new DiaryPhotoViewModel(p.Source, p.LocalTime)).ToList();
            photos.AddRange(groupPhotos);
            var title = DiaryPresentation.GetPhotoTileTitle(group.Day, group.Part);
            var tile = new DiaryPhotoTileViewModel(title, groupPhotos, group.HiddenPhotoCount, openPhotos);
            entries.Add(new DiaryEntryViewModel(DiaryEntryKind.Photos, string.Empty, Icons.PhotoLibrary, title, tile.CountText, $"{title}, {tile.CountText}")
            {
                SortTime = group.FirstLocalTime,
                PhotoTile = tile
            });
        }

        return new Result(entries, photos);
    }

    private static DiaryPhoto? TakePhotoDuring(DataPoolEntry entry, List<DiaryPhoto> photos)
    {
        if (!entry.HasTimeOfDay || entry.Duration is not { } duration || duration <= TimeSpan.Zero)
        {
            return null;
        }

        var end = entry.LocalTime + duration;
        var index = photos.FindIndex(p => p.LocalTime >= entry.LocalTime && p.LocalTime <= end);
        if (index < 0)
        {
            return null;
        }

        var photo = photos[index];
        photos.RemoveAt(index);
        return photo;
    }

    private static DiaryEntryViewModel CreateEntry(
        DataPoolEntry entry,
        DiaryEntryKind kind,
        string? start,
        string? callNote,
        DiaryPhotoTileViewModel? preview,
        Func<DiaryEntryViewModel, Task>? callBack)
    {
        var line = DiaryPresentation.CreateEntry(entry);
        var lines = new List<DiaryDetailLine>();
        var text = line.Text;
        var detail = line.Detail;
        string? note = null;
        switch (kind)
        {
            case DiaryEntryKind.Trip:
                text = start is null
                    ? string.Format(AppResources.DiaryVehicleTripFormat, entry.Title)
                    : string.Format(AppResources.DiaryTripFromToFormat, start, entry.Title);
                detail = string.Empty;
                if (start is not null)
                {
                    lines.Add(new DiaryDetailLine(AppResources.DiaryDetailStart, start));
                }

                lines.Add(new DiaryDetailLine(AppResources.DiaryDetailDestination, entry.Title));
                break;
            case DiaryEntryKind.Call:
                note = callNote;
                break;
            case DiaryEntryKind.Note:
                note = entry.Title;
                break;
        }

        if (entry.HasTimeOfDay)
        {
            lines.Add(new DiaryDetailLine(
                AppResources.DiaryDetailTime,
                entry.Duration is { } span && span > TimeSpan.Zero
                    ? string.Format(AppResources.DiaryTimeRangeFormat, entry.LocalTime, entry.LocalTime + span)
                    : string.Format(AppResources.DiaryTimeFormat, entry.LocalTime)));
        }

        if (entry.Duration is { } duration && duration > TimeSpan.Zero && kind is DiaryEntryKind.Trip or DiaryEntryKind.Call)
        {
            lines.Add(new DiaryDetailLine(AppResources.DiaryDetailDuration, CallDurationFormatter.Format((int)duration.TotalSeconds)));
        }

        var details = new DiaryEntryDetails
        {
            Lines = lines,
            Note = note,
            Photo = preview,
            PhoneNumber = kind == DiaryEntryKind.Call ? entry.PhoneNumber : null,
            ContactId = kind == DiaryEntryKind.Call ? entry.RelatedContactId : null
        };
        var glyph = kind switch
        {
            DiaryEntryKind.Call => Icons.Call,
            DiaryEntryKind.Trip => Icons.Car,
            DiaryEntryKind.Note => Icons.Edit,
            _ => line.Glyph
        };
        var accessible = string.IsNullOrEmpty(note) ? line.AccessibleText : $"{line.AccessibleText}, {AppResources.DiaryNoteAttachedDescription}";
        if (kind == DiaryEntryKind.Trip)
        {
            accessible = string.Join(", ", new[] { line.HasTime ? string.Format(AppResources.DiaryTimeSpokenFormat, entry.LocalTime) : null, text }.Where(p => !string.IsNullOrEmpty(p)));
        }

        return new DiaryEntryViewModel(kind, line.TimeText, glyph, text, detail, accessible, details, callBack)
        {
            SortTime = entry.LocalTime
        };
    }
}
