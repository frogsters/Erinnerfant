namespace Erinnerfant.Models.Quiz;

/// <summary>
/// Origin of a puzzle photo; stored as a number, so existing values must never change.
/// </summary>
public enum PuzzlePhotoKind
{
    /// <summary>The warm built-in garden photo, so the puzzle is playable without any own photos.</summary>
    BuiltIn = 0,

    /// <summary>A contact photo of the address book; no longer used for new rounds, as these photos are too small.</summary>
    ContactPhoto = 1,

    /// <summary>A photo of the diary or the gallery.</summary>
    DiaryPhoto = 2
}
