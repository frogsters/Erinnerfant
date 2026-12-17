namespace Erinnerfant.Models;

/// <summary>
/// An entry the admin can put into the bottom navigation next to the fixed start entry (issue #98).
/// </summary>
/// <remarks>Stored by name, so members must never be renamed.</remarks>
public enum BottomNavigationItem
{
    /// <summary>The open tasks.</summary>
    Tasks,

    /// <summary>The diary.</summary>
    Diary,

    /// <summary>The appointments.</summary>
    Appointments,

    /// <summary>The lists.</summary>
    Lists,

    /// <summary>The phone app of the device; not offered in the kiosk mode.</summary>
    Phone,

    /// <summary>The games menu.</summary>
    Games,

    /// <summary>The contacts page of the user (issue #119).</summary>
    Contacts
}
