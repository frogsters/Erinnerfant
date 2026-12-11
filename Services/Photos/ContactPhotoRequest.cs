namespace Erinnerfant.Services.Photos;

/// <summary>What a contact-based game asks the photo pool for; contact photos are never filtered by their size.</summary>
/// <param name="Count">The most photos wanted.</param>
/// <param name="FillWithComicPortraits">Whether bundled comic portraits fill in when too few contacts have a photo.</param>
public sealed record ContactPhotoRequest(int Count, bool FillWithComicPortraits = true);
