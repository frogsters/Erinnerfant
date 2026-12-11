namespace Erinnerfant.Services.Photos;

/// <summary>
/// Opens the system photo picker (Android Photo Picker, iOS PHPicker), which needs no storage permission (issue #34).
/// </summary>
public interface IPhotoPicker
{
    /// <summary>Lets the user choose photos. Never throws; a cancelled picker returns an empty list.</summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<IReadOnlyList<PickedPhotoFile>> PickAsync(CancellationToken cancellationToken = default);
}
