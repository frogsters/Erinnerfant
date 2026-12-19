namespace Erinnerfant.Services;

/// <summary>
/// Shell route names shared by <c>AppShell</c> and <see cref="INavigationService"/>.
/// </summary>
public static class Routes
{
    /// <summary>Start page (dashboard) with the main actions and the optional diary widget.</summary>
    public const string Main = "MainPage";

    /// <summary>Standalone diary: the flat timeline of one day at a time, a main entry of the bottom navigation.</summary>
    public const string Diary = "DiaryPage";

    /// <summary>Open tasks (hint cards) with the progress of today, a main entry of the bottom navigation (issue #71).</summary>
    public const string Tasks = "TasksPage";

    /// <summary>
    /// Placeholder tab of the bottom navigation that opens the phone app instead of a page (issue #98); the shell
    /// cancels the navigation to it.
    /// </summary>
    public const string PhoneTab = "PhoneTab";

    /// <summary>Contacts page of the user (issue #119); unlike <see cref="Contacts"/> it needs no admin PIN.</summary>
    public const string ContactsTab = "ContactsTab";

    /// <summary>Daily event log.</summary>
    public const string LogEvent = "LogEventPage";

    /// <summary>Upcoming appointments.</summary>
    public const string Appointments = "AppointmentPage";

    /// <summary>Sub-page of the settings for the initial setup (admin tier).</summary>
    public const string Setup = "SetupPage";

    /// <summary>Settings start page with one entry per settings group (admin tier, issue #74).</summary>
    public const string Settings = "SettingsPage";

    /// <summary>Page of one settings group listing its settings areas (admin tier, issue #74).</summary>
    public const string SettingsGroup = "SettingsGroupPage";

    /// <summary>Sub-page for theme, contrast, colors and text size (admin tier).</summary>
    public const string AppearanceSettings = "AppearanceSettingsPage";

    /// <summary>Sub-page for the optional kiosk mode: screen pinning on start and the home launcher (admin tier, issue #30).</summary>
    public const string KioskSettings = "KioskSettingsPage";

    /// <summary>Sub-page for the central photo pool: pool size and picked own photos (admin tier, issue #34).</summary>
    public const string PhotoSettings = "PhotoSettingsPage";

    /// <summary>Sub-page choosing the contacts and places of the start page and the layout of its widget sections (admin tier).</summary>
    public const string DashboardWidgetSettings = "DashboardWidgetSettingsPage";

    /// <summary>Sub-page choosing and ordering the quick-launch apps of the start page (admin tier, issue #38).</summary>
    public const string QuickLaunchSettings = "QuickLaunchSettingsPage";

    /// <summary>Location of the quick-launch settings below the settings start page, for <see cref="INavigationService.GoToAsync"/>.</summary>
    public const string SettingsQuickLaunch = Settings + "/" + QuickLaunchSettings;

    /// <summary>Sub-page with the curves of the key figures (admin tier, issue #32).</summary>
    public const string AdminDashboard = "AdminDashboardPage";

    /// <summary>Sub-page with the collected profile answers of the "Durchgerüttelt" (admin tier, issue #83).</summary>
    public const string AdminProfile = "AdminProfilePage";

    /// <summary>Location of the initial setup below the settings start page, for <see cref="INavigationService.GoToAsync"/>.</summary>
    public const string SettingsSetup = Settings + "/" + Setup;

    /// <summary>Overview of the active lists.</summary>
    public const string Lists = "ListsPage";

    /// <summary>Sub-page creating a new list.</summary>
    public const string CreateList = "CreateListPage";

    /// <summary>Sub-page showing one list with its entries.</summary>
    public const string ListDetail = "ListDetailPage";

    /// <summary>Sub-page for entering or setting a four-digit PIN.</summary>
    public const string PinEntry = "PinEntryPage";

    /// <summary>Sub-page of the settings for PINs, biometrics and people with roles (admin tier).</summary>
    public const string SecuritySettings = "SecuritySettingsPage";

    /// <summary>Sub-page adding or editing one person (admin tier).</summary>
    public const string PersonEdit = "PersonEditPage";

    /// <summary>Sub-page setting up the help button and the first emergency contact (admin tier).</summary>
    public const string EmergencySettings = "EmergencySettingsPage";

    /// <summary>Sub-page of the settings switching feature packages and individual features (admin tier).</summary>
    public const string FeatureSettings = "FeatureSettingsPage";


    /// <summary>Sub-page capturing what a phone call was about.</summary>
    public const string CallNote = "CallNotePage";

    /// <summary>Sub-page of the settings for places, suggestions, vehicles and location tracking (admin tier).</summary>
    public const string Places = "PlacesPage";

    /// <summary>Route of the places overview with map and list (issue #77), open to every user.</summary>
    public const string PlacesOverview = "PlacesOverviewPage";

    /// <summary>Route of a new place added by the user on the places overview (issue #77); the admin decides if allowed.</summary>
    public const string PlaceAdd = "PlaceAddPage";

    /// <summary>Sub-page adding or editing one place (admin tier).</summary>
    public const string PlaceEdit = "PlaceEditPage";

    /// <summary>Sub-page adding or editing one vehicle of the household (admin tier).</summary>
    public const string VehicleEdit = "VehicleEditPage";

    /// <summary>Sub-page of the settings for contact groups, importance ratings and the address book sync (admin tier).</summary>
    public const string Contacts = "ContactsPage";

    /// <summary>Sub-page of the settings for the proactive hints: minimum call duration and trip thresholds (admin tier).</summary>
    public const string ProactiveSettings = "ProactiveSettingsPage";

    /// <summary>Route of the demo area of the settings (issue #73).</summary>
    public const string DemoSettings = "DemoSettingsPage";

    /// <summary>Sub-page listing the recorded entries of the last days to exclude single ones from evaluation (admin tier).</summary>
    public const string ScoringRecords = "ScoringRecordsPage";

    /// <summary>Games menu with the illustrated game tiles, a random game and the personal bests (issues #26, #27).</summary>
    public const string Games = "GamesPage";

    /// <summary>Sub-page of the games menu playing the picture puzzle, starting with "Wer spielt?" (issue #27).</summary>
    public const string ImagePuzzle = "ImagePuzzlePage";

    /// <summary>Location of the picture puzzle below the games menu, e.g. to continue a kept game from the start page.</summary>
    public const string GamesImagePuzzle = Games + "/" + ImagePuzzle;

    /// <summary>Sub-page of the games menu playing "Finde Hugo", starting with "Wer spielt?" (issue #28).</summary>
    public const string FindHugo = "FindHugoPage";

    /// <summary>Location of "Finde Hugo" below the games menu, e.g. to continue a kept game from the start page.</summary>
    public const string GamesFindHugo = Games + "/" + FindHugo;

    /// <summary>Sub-page of the games menu playing the "Durchgerüttelt", starting with "Wer spielt?" (issue #35).</summary>
    public const string DiceQuiz = "DiceQuizPage";

    /// <summary>Location of the "Durchgerüttelt" below the games menu, e.g. to continue a kept game from the start page.</summary>
    public const string GamesDiceQuiz = Games + "/" + DiceQuiz;

    /// <summary>Sub-page of the games menu playing "Startampel", starting with "Wer spielt?" (issue #45).</summary>
    public const string Stroop = "StroopPage";

    /// <summary>Location of "Startampel" below the games menu.</summary>
    public const string GamesStroop = Games + "/" + Stroop;

    /// <summary>Sub-page of the games menu playing "Klangfolge" (Simon-Says), starting with "Wer spielt?" (issue #46).</summary>
    public const string SimonSays = "SimonSaysPage";

    /// <summary>Location of "Klangfolge" below the games menu.</summary>
    public const string GamesSimonSays = Games + "/" + SimonSays;

    /// <summary>Sub-page of the games menu playing "Blitzschnell", starting with "Wer spielt?" (issue #47).</summary>
    public const string ReactionTest = "ReactionTestPage";

    /// <summary>Location of "Blitzschnell" below the games menu.</summary>
    public const string GamesReactionTest = Games + "/" + ReactionTest;

    /// <summary>Sub-page of the games menu playing "Malstunde", starting with "Wer spielt?" (issue #48).</summary>
    public const string Drawing = "DrawingPage";

    /// <summary>Location of "Malstunde" below the games menu.</summary>
    public const string GamesDrawing = Games + "/" + Drawing;

    /// <summary>Sub-page of the diary with the calm morning review of yesterday and the last week (issue #49).</summary>
    public const string MorningRoutine = "MorningRoutinePage";

    /// <summary>Location of the morning review below the diary, e.g. opened by the morning card.</summary>
    public const string DiaryMorningRoutine = Diary + "/" + MorningRoutine;

    /// <summary>Sub-page playing the "Erinnerungs-Quiz" with a question source chosen at launch (issue #49).</summary>
    public const string MemoryQuiz = "RecallQuizPage";

    /// <summary>Sub-page assigning one contact to a group and rating it (admin tier).</summary>
    public const string ContactEdit = "ContactEditPage";

    /// <summary>Contact editor of the phonebook on the phone page, without the admin PIN (issue #97).</summary>
    public const string PhoneContactEdit = "PhoneContactEditPage";

    /// <summary>Sub-page with the own clock and the alarms, opened by a tap on the start page clock (issue #106).</summary>
    public const string Clock = "ClockPage";

    /// <summary>Sub-page setting or changing one alarm of the clock page (issue #106).</summary>
    public const string AlarmEdit = "AlarmEditPage";

    /// <summary>News page showing articles from enabled DACH and custom RSS feeds (issue #120).</summary>
    public const string News = "NewsPage";

    /// <summary>Sub-page configuring pre-configured DACH news sources and custom RSS feeds (admin tier, issue #120).</summary>
    public const string NewsSettings = "NewsSettingsPage";

    /// <summary>Built-in senior-friendly article and news-site view with preview image and domain restriction (issue #123).</summary>
    public const string NewsArticle = "NewsArticlePage";

    /// <summary>In-app page showing a public web document such as the privacy policy without leaving the app (issue #145).</summary>
    public const string DocumentViewer = "DocumentViewerPage";

    /// <summary>Minimal in-app WebView page for URL shortcuts while pinned kiosk mode is active (issue #160).</summary>
    public const string WebShortcut = "WebShortcutPage";

    /// <summary>Caregiver page saving a shared browser or in-app web link onto the start page (issue #161).</summary>
    public const string SaveWebShortcut = "SaveWebShortcutPage";

    /// <summary>Location of <see cref="SaveWebShortcut"/> below the start page, e.g. after caregiver PIN unlock (issue #161).</summary>
    public const string MainSaveWebShortcut = Main + "/" + SaveWebShortcut;

    /// <summary>Sub-page listing all Android permissions and system roles with their live status (admin tier, issue #124).</summary>
    public const string PermissionsSettings = "PermissionsSettingsPage";

    /// <summary>Senior overview of curated memory galleries (issue #128).</summary>
    public const string Galleries = "GalleriesPage";

    /// <summary>Senior detail view browsing photos of one curated gallery with optional read-aloud (issue #128).</summary>
    public const string GalleryViewer = "GalleryViewerPage";

    /// <summary>Admin page listing and managing curated memory galleries (admin tier, issue #128).</summary>
    public const string GalleryManagement = "GalleryManagementPage";

    /// <summary>Admin page editing one curated gallery and its photo descriptions (admin tier, issue #128).</summary>
    public const string GalleryEdit = "GalleryEditPage";
}
