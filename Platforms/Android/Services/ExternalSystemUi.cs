using Erinnerfant.Services.Security;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// Marks that the app itself opens an Android permission dialog, role request or system settings page, so returning from
/// it keeps the caregiver area and the page that opened it (issue #150).
/// </summary>
internal static class ExternalSystemUi
{
    /// <summary>Call right before the system screen is requested. Does nothing while the services are not ready.</summary>
    public static void Begin()
    {
        try
        {
            IPlatformApplication.Current?.Services.GetService<IExternalSystemUiGuard>()?.Begin();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Never block a permission request because of the marker.
        }
    }
}
