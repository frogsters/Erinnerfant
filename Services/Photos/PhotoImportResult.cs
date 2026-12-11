namespace Erinnerfant.Services.Photos;

/// <summary>The outcome of adding picked photos to the app.</summary>
/// <param name="Imported">How many photos were added.</param>
/// <param name="SkippedScreenshots">How many screenshots were left out.</param>
/// <param name="Failed">How many photos could not be added, e.g. an unknown format or a full photo store.</param>
public sealed record PhotoImportResult(int Imported, int SkippedScreenshots, int Failed);
