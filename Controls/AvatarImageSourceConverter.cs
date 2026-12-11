using System.Globalization;

namespace Erinnerfant.Controls;

/// <summary>
/// Converts the photo path or URI of a proactive card into an <see cref="ImageSource"/>. Android contact photos are
/// <c>content://</c> URIs that are read through the content resolver; a photo that cannot be read leaves the initials
/// or the icon behind it visible.
/// </summary>
public sealed class AvatarImageSourceConverter : IValueConverter
{
    /// <inheritdoc />
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string path || string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

#if ANDROID
        if (path.StartsWith("content://", StringComparison.OrdinalIgnoreCase))
        {
            return ImageSource.FromStream(() => OpenContent(path));
        }
#endif

        return Uri.TryCreate(path, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
            ? ImageSource.FromUri(uri)
            : ImageSource.FromFile(path);
    }

    /// <inheritdoc />
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();

#if ANDROID
    private static Stream? OpenContent(string path)
    {
        try
        {
            return Android.App.Application.Context.ContentResolver?.OpenInputStream(Android.Net.Uri.Parse(path)!);
        }
        catch (Exception ex) when (ex is Java.Lang.SecurityException or Java.IO.FileNotFoundException)
        {
            // The contact or the permission is gone; the initials stay visible.
            return null;
        }
    }
#endif
}
