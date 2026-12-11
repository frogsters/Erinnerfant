namespace Erinnerfant.Services.Photos;

/// <summary>A photo chosen in the system photo picker, not yet copied into the app.</summary>
/// <param name="FileName">The file name the picker reports.</param>
/// <param name="OpenAsync">Opens the photo for reading.</param>
public sealed record PickedPhotoFile(string FileName, Func<CancellationToken, Task<Stream>> OpenAsync);
