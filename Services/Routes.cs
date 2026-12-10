namespace Erinnerfant.Services;

/// <summary>
/// Shell route names shared by <c>AppShell.xaml</c> and <see cref="INavigationService"/>.
/// </summary>
public static class Routes
{
    /// <summary>Start page with date, appointments and actions.</summary>
    public const string Main = "MainPage";

    /// <summary>Daily event log.</summary>
    public const string LogEvent = "LogEventPage";

    /// <summary>Recall of yesterday's events.</summary>
    public const string Recall = "RecallPage";

    /// <summary>Upcoming appointments.</summary>
    public const string Appointments = "AppointmentPage";

    /// <summary>Initial setup.</summary>
    public const string Setup = "SetupPage";

    /// <summary>Appearance settings.</summary>
    public const string Settings = "SettingsPage";
}
