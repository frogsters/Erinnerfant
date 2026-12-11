using Erinnerfant.Resources.Strings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Photos.Maui;

/// <summary><see cref="IPhotoPicker"/> using the MAUI <see cref="MediaPicker"/> with multiple selection.</summary>
public sealed class MauiPhotoPicker : IPhotoPicker
{
    /// <summary>The most photos chosen at once.</summary>
    private const int SelectionLimit = 30;

    private readonly ILogger<MauiPhotoPicker> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MauiPhotoPicker"/> class.
    /// </summary>
    public MauiPhotoPicker(ILogger<MauiPhotoPicker> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PickedPhotoFile>> PickAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var options = new MediaPickerOptions { SelectionLimit = SelectionLimit, Title = AppResources.PhotoSettingsPickerTitle };
            var results = await MainThread.InvokeOnMainThreadAsync(() => MediaPicker.Default.PickPhotosAsync(options));
            return results?
                .Where(r => r is not null)
                .Select(r => new PickedPhotoFile(r.FileName, _ => r.OpenReadAsync()))
                .ToList() ?? [];
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Picking own photos failed");
            return [];
        }
    }
}
