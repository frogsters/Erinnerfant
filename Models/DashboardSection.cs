namespace Erinnerfant.Models;

/// <summary>
/// A section of the start page whose position the admin can choose (issue #72).
/// </summary>
/// <remarks>Stored by name, so members must never be renamed; new members are appended to the order automatically.</remarks>
public enum DashboardSection
{
    /// <summary>The favorite contacts to call.</summary>
    Contacts,

    /// <summary>The places.</summary>
    Places,

    /// <summary>The open lists.</summary>
    Lists,

    /// <summary>The quick-launch apps.</summary>
    Apps,

    /// <summary>The optional appointments widget (issue #100); off until the admin switches it on.</summary>
    Appointments,

    /// <summary>The configurable rotating memory photos widget (issue #128); hidden automatically when no photos exist.</summary>
    GalleryPhotos
}
