namespace Erinnerfant.Models.HomeWidgets;

/// <summary>
/// Logical app group used to organize widgets in the caregiver catalog (issue #149).
/// </summary>
public enum HomeWidgetCategory
{
    /// <summary>Clock, next alarm and weather.</summary>
    ClockAndWeather = 0,

    /// <summary>Phone, recent calls and favorite contacts.</summary>
    PhoneAndContacts = 1,

    /// <summary>Open tasks and reminders.</summary>
    Tasks = 2,

    /// <summary>Diary and recent entries.</summary>
    Diary = 3,

    /// <summary>Upcoming appointments.</summary>
    Appointments = 4,

    /// <summary>Open lists or a single chosen list.</summary>
    Lists = 5,

    /// <summary>Saved places.</summary>
    Places = 6,

    /// <summary>Rotating memory photos and galleries.</summary>
    Galleries = 7,

    /// <summary>Games and brain training.</summary>
    Games = 8,

    /// <summary>News headlines.</summary>
    News = 9,

    /// <summary>External quick-launch apps.</summary>
    Apps = 10,

    /// <summary>Simple large app-icon shortcuts, especially as app-icon replacement in kiosk mode.</summary>
    Icons = 11
}
