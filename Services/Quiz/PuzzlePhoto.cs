using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The photo of a picture puzzle round.
/// </summary>
/// <param name="Source">The contact photo URI or file path, or the asset name of a built-in photo.</param>
/// <param name="Kind">Where the photo comes from.</param>
public sealed record PuzzlePhoto(string Source, PuzzlePhotoKind Kind);
