namespace Erinnerfant.Services;

/// <summary>
/// Shell route names shared by <c>AppShell</c> and <see cref="INavigationService"/>.
/// </summary>
public static class Routes
{
    /// <summary>Start page with the diary timeline and the main actions.</summary>
    public const string Main = "MainPage";

    /// <summary>Daily event log.</summary>
    public const string LogEvent = "LogEventPage";

    /// <summary>Upcoming appointments.</summary>
    public const string Appointments = "AppointmentPage";

    /// <summary>Initial setup.</summary>
    public const string Setup = "SetupPage";

    /// <summary>Appearance settings.</summary>
    public const string Settings = "SettingsPage";

    /// <summary>Overview of the active lists.</summary>
    public const string Lists = "ListsPage";

    /// <summary>Sub-page creating a new list.</summary>
    public const string CreateList = "CreateListPage";

    /// <summary>Sub-page showing one list with its entries.</summary>
    public const string ListDetail = "ListDetailPage";

    /// <summary>Sub-page for entering or setting a four-digit PIN.</summary>
    public const string PinEntry = "PinEntryPage";

    /// <summary>Security settings: PINs, biometrics and people with roles (admin tier).</summary>
    public const string SecuritySettings = "SecuritySettingsPage";

    /// <summary>Sub-page adding or editing one person (admin tier).</summary>
    public const string PersonEdit = "PersonEditPage";

    /// <summary>Sub-page setting up the help button and the first emergency contact (admin tier).</summary>
    public const string EmergencySettings = "EmergencySettingsPage";

    /// <summary>Feature packages and individual features switched per installation (admin tier).</summary>
    public const string FeatureSettings = "FeatureSettingsPage";

    /// <summary>Recent phone calls and manual call entry.</summary>
    public const string CallLog = "CallLogPage";

    /// <summary>Sub-page capturing what a phone call was about.</summary>
    public const string CallNote = "CallNotePage";

    /// <summary>Places, suggestions, vehicle and location tracking settings (admin tier).</summary>
    public const string Places = "PlacesPage";

    /// <summary>Sub-page adding or editing one place (admin tier).</summary>
    public const string PlaceEdit = "PlaceEditPage";

    /// <summary>Sub-page adding or editing one vehicle of the household (admin tier).</summary>
    public const string VehicleEdit = "VehicleEditPage";

    /// <summary>Contact groups with importance ratings and the address book sync (admin tier).</summary>
    public const string Contacts = "ContactsPage";

    /// <summary>Sub-page assigning one contact to a group and rating it (admin tier).</summary>
    public const string ContactEdit = "ContactEditPage";
}
