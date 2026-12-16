using System.Globalization;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Photos;

/// <summary>Builds the German confirmation texts for photos shared with Erinnerfant (issue #105).</summary>
public static class SharedPhotoMessages
{
    /// <summary>Gets the message for an import result, e.g. "3 Fotos hinzugefügt".</summary>
    public static string ForImport(PhotoImportResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var message = result.Imported switch
        {
            0 => AppResources.SharedPhotosNoneAdded,
            1 => AppResources.SharedPhotosAddedOne,
            _ => string.Format(CultureInfo.CurrentCulture, AppResources.SharedPhotosAddedManyFormat, result.Imported),
        };

        if (result.SkippedScreenshots > 0)
        {
            message += " " + string.Format(CultureInfo.CurrentCulture, AppResources.PhotoSettingsImportScreenshotsFormat, result.SkippedScreenshots);
        }

        if (result.Failed > 0)
        {
            message += " " + string.Format(CultureInfo.CurrentCulture, AppResources.PhotoSettingsImportFailedFormat, result.Failed);
        }

        return message;
    }
}
