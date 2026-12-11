# Erinnerfant

Cross-platform .NET MAUI app for seniors with mild forgetfulness: log what happened today, look back at it in a simple diary and keep appointments in view.

The full product concept (vision, target group, MVP scope, data model, later features) is in **[CONCEPT.md](CONCEPT.md)** and is the reference for all work in this repository.

## Features

- Initial setup with the user's name (in caregiver mode)
- Daily event log ("Was war heute wichtig?") – text or German speech input via a compact microphone icon inside the text box
- Diary ("Tagebuch") as its own entry of the bottom navigation bar: a calm timeline of the day with logged events, appointments, places and calls, a short look back at yesterday, arrow buttons and swipes to page through the days and a large **Heute** button (see [Diary](#diary))
- Calm start page (dashboard): a header in the app color with a large clock, the date and the weather that collapses while scrolling, a sticky help strip beneath it, stacked hints with their arrival time, favorite contacts as round avatars, place tiles with subtle pictures, the log button and an optional diary widget that sums up the day in one rule-based sentence and can be swiped day by day (see [Start Page](#start-page))
- Appointments from the device calendar (Android) plus locally stored ones
- Simple lists (shopping, packing, tasks, errands, medications, other): add entries by text or voice, check them off with a large check mark; while typing, up to five suggestions from earlier entries (also of finished lists) can be added with one tap; checked entries stay visible (struck through) until the list is finished. Finished lists are hidden, never deleted. Every checked entry becomes an event in the diary ("Einkauf: Milch erledigt").
- Notes on phone calls ("Anrufe"): on Android a background check notices a finished call and asks "Worum ging es?" in a notification; tapping it opens the note page with voice input ready. On iOS, and whenever the call log is not available, calls are entered manually with a contact. Every note becomes an event and is shown with its call in the diary (see [Calls](#calls))
- Places ("Orte", Android): the caregiver enters important places by hand; an optional background location tracking (off by default, always visible while running) learns frequently visited places and suggests them, detects car trips by Bluetooth or speed and keeps raw data for 12, 24 or 36 months (see [Places](#places))
- Contact groups ("Kontakte", Android address book): the caregiver sorts contacts into Familie, Freunde and Bekannte and marks the closest ones with a star or a heart (icons only, never numbers); the diary page then suggests a call now and then as a proactive card in warm words ("Du hast Mama seit drei Wochen nicht angerufen. Ruf doch mal wieder an."), based on the calls the app already knows (see [Contact Groups](#contact-groups))
- Help button ("Hilfe rufen") on the start page: a large red button sends the current position to all admin contacts after a five-second undo window with a large **Abbrechen** button, then confirms calmly what happened; optionally the first emergency contact is called automatically. Delivery to the family needs the upcoming Erinnerfant backend; until then requests are stored on the device (see [Help Button](#help-button))
- Proactive cards ("Hinweiskarten") on top of the diary: one central, extensible card system for hints such as call reminders (later appointments, movement, quiz invitations), two-column cards of constant height, a deep tone in the foreground (mutable by the caregiver) and a dedicated Android notification channel in the background (see [Proactive Cards](#proactive-cards))
- Elephant tamagotchi ("Erinnerfant"): in the normal view the start page header becomes a sky with a meadow or desert, the weather moves beside the clock and the elephant stands on the right; it is fed by calls with known contacts, recognized places, diary entries and play time of the last 48 hours – never by game results – and is happy, sad or (playfully) grumpy (see [Elephant Tamagotchi](#elephant-tamagotchi))
- Key figure dashboard ("Kennzahlen", admin tier): curves of calls, places, diary entries, play time and overall activity over 7 days, 1 month, 3 months, 1 year or 3 years (see [Key Figures](#key-figures))
- Games ("Spiele", Gedächtnis-Plus): an illustrated games menu with the picture puzzle ("Bilder-Puzzle") as the first game – ten fixed levels from a 3×3 board with helper frames to 4×4 boards with turned pieces and a time limit, large photos (at least 800 px per side, never small contact photos) or bundled pictures, the solved picture stays in view after the last move, a "Wer spielt?" choice between the main user and a guest (guests never count), adaptive difficulty, personal bests, a daily invitation card and games that can be continued later (see [Games](#games))
- Senior-friendly UI: bottom navigation bar (Start, Tagebuch, Termine, Listen, Anrufe) plus flyout menu, compact cards with touch targets of at least 48 dp, one interaction pattern for all widgets, calm design
- Settings: theme (light/dark/system), contrast (device/normal/high, WCAG AA/AAA), colors (Material You or Erinnerfant blue, Android 12+) and text size (very small/small/normal/large/extra large) with proportional spacing, applied live and saved; all settings pages use the fixed size "Sehr klein" and open from a compact tile start page
- Android 11+ UI: Material You dynamic colors with guaranteed WCAG contrast, edge-to-edge layout, respect for the system font size and high contrast, predictive back gesture (see [Appearance and Accessibility](#appearance-and-accessibility))
- Two-tier security: the senior uses the daily functions without any PIN; settings, setup, people and roles are only visible in caregiver mode, opened with a separate four-digit admin PIN. Optional app lock with fingerprint/face and a user PIN as fallback (see [Security](#security))
- Optional kiosk mode ("Kioskmodus", Android, off by default): pins Erinnerfant to the screen on start so it is not left by accident, and can make it the home app of a dedicated senior phone (see [Kiosk Mode](#kiosk-mode))
- Feature packages: the caregiver switches packages (Basis, Gedächtnis-Plus, Familie, KI-Helfer) and single functions per installation; switched-off functions disappear from menu and start page (see [Feature Flags](#feature-flags))
- Prepared AI helpers (recall questions, simpler texts, better speech input, OCR) behind `IAiService`, off by default and only via our own backend (see [AI Module](#ai-module))

## Tech Stack

- .NET 10 (LTS) + .NET MAUI 10 (Android 11 / API 30 and newer, iOS)
- MVVM with CommunityToolkit.Mvvm, CommunityToolkit.Maui (speech-to-text)
- SQLite via sqlite-net (local-first, data stays on the device)
- Microsoft.Extensions.DependencyInjection and Logging
- English code with XML documentation, German UI texts in `.resx`

## Getting Started

### Prerequisites

- .NET 10 SDK (pinned via `global.json`, latest feature band allowed)
- MAUI workload: `dotnet workload install maui-android` (or `maui` on Windows/macOS)
- JDK 17
- Android SDK with `platforms;android-36`, `build-tools;36.0.0`, `platform-tools`
- iOS / Mac Catalyst: a Mac with Xcode (see [#6](https://github.com/frogsters/Erinnerfant/issues/6))

### Build (Linux / Android)

```bash
export DOTNET_ROOT=/path/to/dotnet
export JAVA_HOME=/path/to/jdk-17
export ANDROID_HOME=/path/to/android-sdk
export PATH="$DOTNET_ROOT:$JAVA_HOME/bin:$PATH"

dotnet build Erinnerfant.sln          # app (Android on Linux) + tests
dotnet test tests/Erinnerfant.Tests   # unit tests, no Android SDK needed
```

The debug APK is written to `bin/Debug/net10.0-android/at.erinnerfant.app-Signed.apk`.
If the SDK paths are not picked up from the environment, pass them explicitly:
`-p:AndroidSdkDirectory=$ANDROID_HOME -p:JavaSdkDirectory=$JAVA_HOME`.

Release APK (signed with the default debug keystore):

```bash
dotnet publish Erinnerfant.csproj -f net10.0-android -c Release -p:AndroidPackageFormat=apk -p:RuntimeIdentifiers=android-arm64   # arm64 only, smaller
```

On Linux only the Android target is built; iOS and Mac Catalyst are added automatically on macOS.

Startup smoke test on a connected device or emulator (x86_64 emulator images also run arm64 APKs):

```bash
tools/android-smoke-test.sh bin/Release/net10.0-android/publish/at.erinnerfant.app-Signed.apk
```

### Diagnostics

- Debug builds validate the whole DI graph on start (`ValidateOnBuild`, `ValidateScopes`).
- Unhandled exceptions (`AppDomain`, unobserved tasks, Android) are logged and the last one is kept in `last-crash.txt` in the app data directory (`CrashLog`); a crash of the previous run is logged on the next start.

## Project Structure

| Folder | Purpose |
|--------|---------|
| `Models/` | Domain entities (`Person`, `PersonRole`, `Event`, `Appointment`, `List`, `ListItem`, `ListType`, `FeaturePackage`, `FeatureFlag`, `CallRecord`, `CallLogEntry`, `CallDirection`, `ListItemTextUsage`, `Place`, `LocationSample`, `LocationCluster`, `PlaceVisit`, `DriveTrip`, `PlaceTrackingSettings`, `SocialContact`, `ContactPhoneNumber`, `ContactGroup`, `ContactImportance`, `EmergencyAlertRecord`, `EmergencyAlertStatus`, `EmergencySettings`, `ProactiveCard`, `ProactiveDelivery`, `ScoredRecordKind`, `EvaluationLimits`) |
| `Data/` | Persistence: `ISqliteConnectionProvider` (one connection, creates/upgrades all tables), `IDatabaseService`, `IPersonRepository`, `IListRepository`, `IFeatureFlagRepository`, `ICallRecordRepository`, `IPlaceRepository`, `ILocationHistoryRepository`, `IPlaceTrackingSettingsStore`, `IContactRepository`, `IEmergencyAlertRepository`, `IEmergencySettingsStore`, `ICardRepository`, `IProactiveDeliveryRepository`, `IScoringExclusionRepository` |
| `Services/` | App services behind interfaces (data pool, proactive cards and worker, games (quiz, scoring and adaptive engines), diary summary, lists, calls, places, contacts, help button, kiosk mode, security, feature flags, AI, network, speech, calendar, theming, system accessibility, navigation, dialogs, routes); MAUI-bound implementations sit in `Maui/` subfolders |
| `ViewModels/` | MVVM logic; all derive from `ViewModelBase` (busy state, error handling) |
| `Views/` | XAML pages, no logic beyond binding |
| `Resources/Strings/` | `AppResources.resx` – all German UI texts |
| `Resources/Styles/` | `Styles.xaml` – central styles; colors, font sizes and spacing are `DynamicResource` |
| `Resources/Themes/` | Four palettes (light/dark × normal/high contrast), base font sizes (`Sizes.xaml`) and base spacing (`Spacing.xaml`), swapped at runtime by `ThemeService`; `SettingsSizes` holds the fixed sizes of the settings pages; the normal-contrast palettes are the fallback for Material You colors |
| `Resources/Fonts/` | Material Icons (Outlined, Apache-2.0, see `licenses/`) |
| `Resources/AppIcon/`, `Resources/Splash/` | Elephant logo (white on `#1D5BBF`) as SVG: adaptive app icon and splash screen |
| `Controls/` | Reusable controls (`FlyoutMenu`, `ActionCard`, `InteractiveWidgetCard`, `MicrophoneIconButton`, `TrackingStatusBanner`) |
| `tests/Erinnerfant.Tests/` | xUnit tests for MAUI-free logic incl. services and SQLite repositories on a temporary database (source files are linked from the app) |
| `Platforms/` | Platform entry points and native services (calendar, biometrics, call log, call notification, background job, location foreground service, Bluetooth vehicle monitor, address book, help button location and call, kiosk screen pinning and home launcher alias); iOS/Mac Catalyst unverified |
| `AppAccessCoordinator.cs` | Creates the window and the shell; enforces the security tiers and feature flags in the UI: loads the flags on start, route guard, lock on background, user lock screen; opens the call note requested by the notification and keeps the background call check and the location tracking in sync |
| `tools/` | `android-smoke-test.sh`: installs and cold-starts an APK and fails on a crash |

## Conventions

- Coding style is defined in [`.editorconfig`](.editorconfig) (file-scoped namespaces, `_camelCase` private fields, `I` prefix for interfaces, `Async` suffix).
- Services are registered in `MauiProgram.cs` against interfaces and injected via constructors.
- UI texts live only in `AppResources.resx`; XAML uses `{x:Static strings:AppResources.Key}`. After adding a key, regenerate `AppResources.Designer.cs` (Visual Studio / Rider do this automatically).
- Pages use named styles from `Styles.xaml` instead of local sizes and colors; never `StaticResource` for palette colors, font sizes or the spacing keys of `Spacing.xaml` (`SizeScalerTests` checks this). Touch target sizes stay fixed in `Styles.xaml`.
- Every settings page (all routes in `AdminRoutes`) merges `<themes:SettingsSizes />` into its `ContentPage.Resources`; `SettingsTypographyTests` checks this.
- Speech input sits as `MicrophoneIconButton` at the trailing edge of the text box, so the primary action ("Speichern", "Hinzufügen") stays the leading button.
- Settings enums are stored by name in the preferences and have fixed values (new members are appended), so existing settings keep their meaning.
- New palette colors must be added to all four `Resources/Themes/*.xaml`, to `ThemeColorKeys`/`ThemePalette` and, if they carry text, to `PaletteContrastRules`; `PaletteContrastTests` checks the XAML palettes, `DynamicPaletteBuilder` enforces the same rules on Material You colors.
- The root `ScrollView` of every page uses `PageScrollView` (edge-to-edge safe areas); headlines declare `SemanticProperties.HeadingLevel`, icon-only buttons and tappable cards a `SemanticProperties.Description`. Controls with text use `MinimumHeightRequest`, never a fixed `HeightRequest`. `AccessibilityMarkupTests` and `EdgeToEdgeConfigurationTests` check this.
- Back navigation only through MAUI (`OnBackButtonPressed`) and the AndroidX `OnBackPressedDispatcher`; never override the deprecated `Activity.OnBackPressed`.
- Comments only where the code is not self-explanatory.
- Database schema changes go through the model classes: `SqliteConnectionProvider` calls `CreateTableAsync` for every table, which adds new tables and columns to existing databases. Enum values are stored as integers, so new members are appended only.
- `Models`, `Data` and the domain services must stay MAUI-free so they can be tested.
- Nothing that `App` depends on may create pages or controls in its constructor: they would be built before `App.xaml` has loaded the styles and fail on `StaticResource` (#16). Create the shell in `CreateWindow`.

## Appearance and Accessibility

The Android 11+ UI upgrade ([#20](https://github.com/frogsters/Erinnerfant/issues/20)) builds on the minimum version API 30 and keeps the senior-friendly ergonomics (touch targets of at least 48 dp, 56 dp buttons and rows, calm layout):

- **Material You (Android 12+):** `AndroidDynamicColorProvider` reads the wallpaper tonal palettes (`system_accent1/2_*`, `system_neutral1/2_*`). `DynamicPaletteBuilder` maps them onto the normal-contrast palette and runs `ColorContrastHelper` (WCAG 2.x) over every pair in `PaletteContrastRules`: text needs 4.5:1, outlines 3:1; colors that miss it are moved towards black or white. If no accessible palette results, the Erinnerfant palette (`#1D5BBF`) stays. On Android 11 and other platforms `UnsupportedDynamicColorProvider` keeps the Erinnerfant palette. High contrast is never tinted: `LightHigh`/`DarkHigh` keep their fixed AAA colors. Setting "Farben" (only on Android 12+): "Dynamische Systemfarben (Material You)" (default) or "Erinnerfant-Blau", stored as `settings.dynamicColors`.
- **System accessibility:** `AndroidSystemAccessibilityService` reads the system font scale and high contrast (high contrast text; on Android 14+ also the contrast level "high"). Contrast "Wie das Gerät" (default for new installations) follows the device; an explicit "Normal" or "Hoch" always wins. Android scales the text by the system font size itself; `ThemeResolver.GetEffectiveFontScale` reduces the in-app text size so the combined scale stays at most 2.0 (never below the system size), so large text is not clipped. The settings page notes an enlarged system font.
- **Edge-to-edge:** `MainActivity` calls `EdgeToEdge.Enable`; `Erinnerfant.SplashTheme` (based on `Maui.SplashTheme`, so `splash.svg` stays) starts with transparent bars and the cutout mode `shortEdges`. MAUI's window inset listener pads the content: the root `ScrollView` of every page obeys status bar, display cutout, gesture bar and keyboard (`SafeAreaEdges="All"`). `AndroidSystemBarService` switches the bar icons via `WindowInsetsControllerCompat` whenever light/dark changes and gives the bars the page color on Android 11–14.
- **Gesture navigation:** back goes through the AndroidX `OnBackPressedDispatcher` registered by MAUI; the manifest opts into predictive back (`enableOnBackInvokedCallback`). The flyout opens with the menu button. Horizontal swipe gestures (the diary timeline and widgets) must keep clear of the system gesture insets at the left and right edge (`WindowInsetsCompat.Type.SystemGestures()`, typically about 24 dp), where Android reserves the back gesture.
- **Text size and spacing ([#23](https://github.com/frogsters/Erinnerfant/issues/23)):** five tiers "Sehr klein" (0.75), "Klein" (0.85), "Normal", "Groß" (1.2) and "Sehr groß" (1.4); `TextScale.ExtraSmall` was appended with the stored name `ExtraSmall`, so earlier settings keep their meaning. `SizeScaler` scales the base spacing of `Spacing.xaml` (page margins, card, row, option, input and button paddings, gaps) proportionally with the tier, so "Sehr klein" fits more on the screen; touch targets (48/56 dp) never shrink.
- **Settings pages:** caregivers manage the settings, so every settings page always uses the tier "Sehr klein" (`SettingsTypography`), whatever size the senior chose for the app. Each page merges `SettingsSizes` into its own resources; this overrides the font size and spacing keys for that page only, without touching the stored setting and without flicker. The preview on **Darstellung** keeps the app-wide size through the `AppTier…` keys that `ThemeService` adds next to every font size.
- **Settings start page:** the menu has a single entry **Einstellungen** (`SettingsPage`) with two-column keyword tiles (plain `Grid` rows of `SettingsTileView`; never a `FlexLayout`, whose measured height on Android can leave tiles untappable) for Darstellung, PIN & Personen, Notfall, Kontakte, Orte, Funktionen and Einrichtung. Each area is a sub-page registered in `AppShell` (back leads to the tiles); tiles of disabled features are hidden via `FeatureRoutes`, and opening an area requires the unlocked admin tier.
- **Live updates:** `ThemeService` re-applies only when an input changed (settings, device theme, wallpaper colors, system accessibility); `MainActivity` triggers `IThemeService.Refresh` on resume and on configuration changes.

## Diary

The diary is a flat timeline with its own page ([#19](https://github.com/frogsters/Erinnerfant/issues/19)); it replaces the former recall screen and sits behind the feature `Diary` (`Base` package, on by default).

- **Navigation:** `AppShell` puts the daily main destinations into a bottom navigation bar (`FlyoutItem` `MainTabs`): **Start**, **Tagebuch** (`DiaryPage`, route `DiaryPage`), **Termine**, **Listen** and **Anrufe**. **Protokoll** (opened from the large log button) and **Einstellungen** (admin tier) stay top-level pages of the flyout menu, which lists every destination. Tabs of disabled features are hidden (`AppShell` follows `FlagsChanged` via `FeatureRoutes`); all routes (`//MainPage`, `//DiaryPage`, …) are unchanged.
- **Layout** (`DiaryPage`, `DiaryViewModel` + `DiaryTimelineViewModel`): the proactive card feed on top (see [Proactive Cards](#proactive-cards)), followed by a navigation row with a left arrow ("Vorheriger Tag"), a large centered **Heute** button and a right arrow ("Nächster Tag", disabled on today), then the day as a large heading ("Heute", "Gestern", "Vorgestern", "Vor 5 Tagen") with the date. Swiping left shows the next day, swiping right the previous one. `DiaryViewModel.CreateLocation(day)` opens the page on a given day (`DiaryPage?day=yyyy-MM-dd`); `DiaryDayCursor` keeps the shown day out of the future and follows today over midnight.
- **Entries** (`DiaryEntryViewModel`, `DiaryPresentation`): time (or none for events logged before version 1.5), title and detail, ordered by time. Logged events, appointments (from `DeviceCalendar`), place visits (`Places`; car trips as "Fahrt: …") and calls (`CallLog`; named after the person, the contact or the call log, with the call note as detail). Today additionally shows a compact preview of yesterday (at most four entries) that opens yesterday when tapped. Empty days show a calm message; if a source could not be read, a quiet hint says that some entries may be missing. The timeline follows today over midnight.
- **Shared data pool** (`Services/DataPool/`, MAUI-free): `IDataPoolService` merges read-only `DataPoolEntry` records of a `DataPoolRange` from one `IDataPoolSource` per kind (`EventDataPoolSource`, `AppointmentDataPoolSource`, `PlaceDataPoolSource`, `CallDataPoolSource`) and offers the social contacts via `GetContactsAsync`. Sources of disabled features are skipped; a failing source is logged and reported in `DataPoolResult.FailedSources`, it never throws to the UI. The pool is the common layer for the diary and the later quizzes; it never writes.
- `Event.LoggedAtUtc` (new, nullable) records when an event was logged, so the diary can order a day by time; older events keep `null`.

## Proactive Cards

Central card system of [#24](https://github.com/frogsters/Erinnerfant/issues/24) (`Services/Cards/`, MAUI-free except the Android alert service).

- **Model** (`ProactiveCard`, own SQLite table via `ICardRepository`): type (`General`, `ContactReminder`, `Appointment`, `Movement`, `QuizInvitation`, `OpenGame`), category, title, short text, optional detail text, photo path or icon glyph, accent, creation time, a primary action with payload (`Call`, `Navigate`) and optional secondary actions (`Dismiss`, `Info`, `Later`), status (`Active`, `Dismissed`, `Parked` with `ParkedUntilUtc`, `Completed`). New card types only need a producer that publishes cards.
- **Service** (`ICardService`): producers publish (upsert by `SourceKey`, so a repeated publish never duplicates a card), the service pre-truncates the short text at a word boundary to about 80 characters with "…" (`CardText`), lists visible cards chronologically and dismisses, parks ("Später erinnern", 3 hours), completes or retires cards. `CardsChanged` refreshes the feed live.
- **Feed** (`CardFeedViewModel`, `ProactiveCardViewModel`, `ProactiveCardView`): on top of the diary page above the timeline. Left a round contact photo, initials or the type icon in the accent color; right a bold one-line title and exactly two lines of text with ellipsis. All cards share one height at every text size tier: the card text grows only up to „Groß“ (`CardTypography`, `Card*` font keys, incl. the system font scale), the rest of the app keeps its size. New cards arriving while the page is scrolled are held back until scrolling has stopped (`CardFeedBuffer`).
- **Interaction:** the same pattern as all widgets (`InteractiveWidgetCard`): a tap runs the main action (a contact card calls directly and is then done); long-press or the three-dot button opens the secondary actions, only if a card has any.
- **Alerts** (`CardAlertCoordinator`, `CardAlertPolicy`, `ICardAlertService`): a new card plays a loud deep tone when the app is in the foreground and the feed is not scrolled (after scrolling, the tone follows once it has stopped; at most one tone every 10 seconds). The caregiver can mute it under Darstellung → "Ton bei neuen Hinweiskarten" (`AppSettings.MuteCardTones`). In the background, Android shows a notification in the channel "Hinweiskarten" (high importance, the same tone, vibration); dismissing or completing the card withdraws it. The tone is generated by `tools/generate-card-alert-tone.py`.

## Proactive Worker

Periodic evaluation of the data pool for proactive hints ([#22](https://github.com/frogsters/Erinnerfant/issues/22), `Services/Proactive/`, MAUI-free except the Android scheduler). It publishes only through `ICardService` of #24.

- **Worker** (`IProactiveWorkerService`, `ProactiveWorkerService`): runs every 45 minutes (`ProactiveWorkerOptions.Interval`, 30–60 minutes sensible), on app start and on return from the background; never throws, a second run while one is active is skipped. Android schedules it as a persisted periodic `JobScheduler` job (`AndroidProactiveWorkerScheduler`, `ProactiveWorkerJobService`, survives reboots); other platforms register `UnsupportedProactiveWorkerScheduler`. `AppAccessCoordinator` only knows the scheduler and resolves the worker lazily, so the app start never builds the worker's object graph.
- **Pipeline:** producers (`IProactiveCardProducer`) are asked in priority order – appointments > contact reminders > movement hints (`ProactiveProducerPriority`); medications stay a separate system. Each producer returns candidates and the source keys that are still current; cards that are no longer due are retired. A failing producer is logged and skipped. The first producer is `ContactReminderCardProducer`.
- **Budget** (`ProactiveSchedule`): at most 1 hint per hour (rolling) and 4 per local day, no hints during the quiet hours 21:00–08:00. Every delivery is stored in the `ProactiveDelivery` table (`IProactiveDeliveryRepository`, kept 30 days), so the budget survives restarts. Dismissing a card silences its type for the rest of the local day (read from the dismissed cards of #24); other types still come. A card whose source key already exists (shown, parked or dismissed) is never delivered again.
- **Contact reminders:** one person per card with photo and a call on tap, separate cards within the global budget. The order rotates with a weighted random choice (`ContactReminderRotation`, `IRandomProvider` injectable for tests): more overdue contacts are favored, contacts reminded in the last 7 days less. A contact that was called yesterday or today for at least the minimum duration (default 60 s, configurable down to 30 s; manual entries count, missed and excluded calls do not) is left out. With only a few due contacts the text varies ("schon wieder" instead of "seit drei Wochen nicht") so repeats do not sound the same; texts are in `AppResources.resx`, the short text is cut at a word boundary to about 80 characters.
- **Plausibility and soft exclude:** vehicle trips shorter than 5 minutes or 2 km (`AppSettings.MinimumTripMinutes`/`MinimumTripMeters`, `TripPlausibility`; the distance is measured from the trip's samples by `TripDistance`, trips without a distance count as implausible) stay in the diary but are marked `IsImplausible` in the data pool and are not evaluated. Calls, place visits, trips and logged events carry `IsExcludedFromScoring` (added by migration, existing rows become `false`); `IScoringExclusionService` sets it, `DataPoolEntry.IsScorable` combines both. Producers and the contact tracker skip such records; raw data is never deleted.
- **Admin page "Hinweise"** (`ProactiveSettingsPage`, `ScoringRecordsPage`, both in `AdminRoutes`): minimum call duration (30–120 s), minimum trip duration and distance, the fixed rules as text, and "Erfasste Einträge prüfen" – the calls, stays, trips and events of the last 7 days with their state ("Wird ausgewertet", "Ausgenommen", "Zu kurz"); a tap excludes a record or includes it again.

## Start Page

The start page (`MainPage`, `MainViewModel`) is a calm dashboard ([#25](https://github.com/frogsters/Erinnerfant/issues/25), redesigned in [#29](https://github.com/frogsters/Erinnerfant/issues/29)). From top to bottom: the header and the help strip (both sticky), then in the scrolling area the stacked hints, the greeting, the large log button, the tracking banner, a game left in the middle, contacts, places and the optional diary widget.

- **Header** (`DashboardHeaderViewModel`): a full-width band without frame or corners in the header color (`#1D5BBF` light, `#164A9E` dark, `#0A2A66` high contrast) that continues the title bar. It shows a large `HH:mm` clock (updated on the minute), the date below ("Freitag, 11. Dezember") and on the right the weather icon, temperature and a short text (with the elephant beside the clock). Screen readers read the whole header as one sentence.
- **Collapsing header** (`DashboardHeaderState`, MAUI-free): scrolling down more than 64 dp collapses the header within 220 ms (cubic out) to a slim bar with the time and a small weather icon with the temperature, without the date; back near the top (12 dp) it expands again. While hints are shown, the slim bar also shows the date above the first hint. With the Android animator duration scale at 0 ("Animationen entfernen") the header switches instantly.
- **Weather** (`IWeatherService`, `OpenMeteoWeatherService`, `Services/Weather/`): the current weather from [Open-Meteo](https://open-meteo.com) (no API key, no account). Only a coarse position (one decimal, about 10 km) is sent and only when location access is already granted – the start page never asks for it. The position comes from the last known location or a balanced, short fix (`ICurrentLocationProvider.GetApproximateLocationAsync`), so it also works indoors, and the weather loads in parallel to the rest of the start page. Results are cached for 30 minutes and an older result is shown for up to 3 hours while offline; without weather the header simply shows clock and date.
- **Help strip:** the help button (#21) sits flush beneath the header – full width, no gap, no corners – and stays at the top while the content scrolls. Three styles (setting **Hilfe-Button auf der Startseite** on **Darstellung**, stored as `settings.helpButtonStyle`): **Auffällig** (red strip "Hilfe rufen", default), **Dezent** (no frame, only the red text "Hilfe anfordern": `#B3261E` light, `#FF7B72` dark) and **Aus**. A change applies as soon as the start page is shown again.
- **Stacked hints** (`HeadsUpStackViewModel`, variant B): the newest visible proactive cards (#24, at most three, then "2 weitere Hinweise im Tagebuch" opens the diary) stacked beneath the header, each with only its own arrival time ("Eingegangen 14:05", "Eingegangen gestern, 18:30") and a gentle slide-in, skipped when animations are removed. Tap runs the main action; long press or the three dots open the menu with "Mehr dazu", "Später erinnern" and "Ausblenden".
- **Contacts** (`DashboardContactsViewModel`): up to six active contacts (heart before star before recently called) as round avatars with photo or initials, name and group, without a surrounding card. Tap calls; the small ••• button or a long press opens "Anrufen" and "Letzte Anrufe".
- **Places** (`DashboardPlacesViewModel`): up to four places with coordinates (home first) as tiles with a subtle picture drawn on the device (`PlaceTileArtView`: house for Zuhause/Familie, pharmacy cross for Apotheke/Arzt, school for the new icon Schule, hills with a pin otherwise). Tap shows the place on the map; the menu offers "Auf der Karte zeigen" and "Weg dorthin" (`IMapLauncher`, walking directions).
- **Anchored menus** (`AnchoredMenuPanel`, `AnchoredMenuCoordinator`): the menu of a hint, contact or place opens directly beneath the item with a short reveal (180 ms) – never as a sheet at the bottom; only one menu is open at a time. Tap and long press come from `PressBehavior`, which reuses `WidgetInteractionState`.
- **Background** (`AmbientBackgroundView`): in the normal view a very subtle, theme-aware gradient with three calm light waves (blue, green, warm). The setting **Einfache Darstellung** (`settings.simpleView`) turns off the waves and place pictures and uses a flat background (`#F6F7F9` light, `#12161F` dark); high contrast always uses the simple view with the flat palette background. The dashboard colors live in `DashboardColors` per palette and are checked for contrast in tests.

- **Diary widget** (`DiaryWidgetViewModel`): shown only while the feature `Diary` is on. It sums up the shown day (today by default) in one sentence built by `IDiarySummaryBuilder` (`Services/Diary/`, MAUI-free, no AI model): it counts appointments, logged entries, calls, place visits and trips and names up to three entries – first the most important one of each type (appointments, entries, calls, the longest visit, trips), then further ones – via templates in `AppResources.resx`, e.g. "Ein Termin, 2 Anrufe und ein Eintrag, darunter Termin „Arzt“ um 10:00 Uhr, Anruf von Anna und „Blumen gegossen“." Days without entries get a warm message. Swipes or the edge arrows browse day by day inside the widget; a tap opens the diary page on the shown day; the secondary actions offer "Zurück zu heute", "Ganzes Tagebuch öffnen" and "Etwas eintragen".
- **Unified widget interaction pattern** (`InteractiveWidgetCard` + MAUI-free `WidgetInteractionState`), for every widget and tile, also the cards of #24: (1) a tap runs `PrimaryCommand`; (2) a long press (500 ms, cancelled by moving the finger) runs `SecondaryCommand`, and while one is set a small round high-contrast three-dot button (32 dp in a 48 dp touch area, text color on surface color, so it inverts on light and dark cards) sits bottom right – the text keeps clear of it; (3) with `PreviousCommand`/`NextCommand` swipes navigate and semi-transparent edge arrows appear only while the widget is used, hiding again after three seconds of inactivity; (4) the three-dot button is a sibling of the swiped card and never moves.

## Games

Games follow the foundation of [#26](https://github.com/frogsters/Erinnerfant/issues/26); the picture puzzle of [#27](https://github.com/frogsters/Erinnerfant/issues/27) is the first one. They belong to the feature `Games` (package `MemoryPlus`), are reached through the flyout entry **Spiele** (`GamesPage`) and the daily invitation card, and are layered as data pool → quiz engine → scoring engine → adaptive engine (`Services/Quiz/`, MAUI-free and unit-tested).

- **Players** (`IPlayerService`): every game starts with "Wer spielt?" (`PlayerPickerView`): a large tile with the main user's photo (`Person.PhotoPath`) or initials, and a guest tile. A calm player bar (`PlayerBar`) stays at the top with **Wechseln**; switching mid-game asks again, ends the running round as `ProfileSwitched` and starts a fresh one. Guest rounds and aborts are never stored and never influence the adaptive engine.
- **Score schema** (SQLite, `IScoreRepository`): every finished round is a `ScoreEntry` (`ScoreValue` 0–100, `CognitiveDimension`, `SourceType`, `QuizType`, `DifficultyLevel`, time, local hour, accuracy, duration, moves, completed flag, soft exclusion flag); aborts are `GameAbortEntry` rows with trigger and the optional reason ("Zu schwer", "Dauert zu lang", "Keine Lust"). `ScoringEngine` keeps the local personal best (`QuizHighScore`, only completed and plausible rounds, rounds under three seconds are softly excluded).
- **Adaptive engine** (`AdaptiveEngine`): two completed rounds of 80+ raise the level, a weak (< 45) or unfinished latest round or two aborts within seven days ease it; levels above 10 unlock only after five completed rounds of 85+ from level 8. `QuizControl` allows pausing or a manual level. **Überrasch mich** picks a game weighted towards weaker cognitive dimensions; **Stufe wählen** chooses the level by hand.
- **Picture puzzle** (`ImagePuzzleEngine`, `ImagePuzzleBoard`, `ImagePuzzleLevelCatalog`, `ImagePuzzlePage`): fixed, deterministic levels – 1–2 are 3×3 with a preview and green frames for correct pieces, 3+ without help, 5+ turn pieces (**Drehen**), 7+ have a time limit, 8–10 are 4×4; a short briefing before each level can be read aloud (`ITextToSpeechService`). Pieces are swapped by tapping two of them or by dragging one onto another. The photo comes from an own photo source (`IPuzzlePhotoCandidateProvider`, e.g. diary or gallery, none registered yet) whose photo measures at least 800 px on both sides (`PhotoSize`, read from the header by `IImageSizeReader` without decoding it), otherwise from the bundled 1024 px pictures in `Resources/Raw/games/`; contact photos are never used and a kept game with one continues with a bundled picture. `IGameImageStore` copies it into the cache. After the last move the solved picture stays on screen, whole and without piece gaps (`SquarePhotoView`), above the result. The score (`SpatialOrientationScoring`) weighs correct pieces, moves against the minimum and time.
- **Continue later**: the board is saved after every move (`GameSession`). **Später weiterspielen** or leaving the page keeps it; the start page then shows an **Offenes Spiel** card with **Weiterspielen**, and the games menu asks "Weiterspielen" or "Neu beginnen".
- **Invitation card** (`QuizInvitationService`): from 9:00 a sequential `QuizInvitation` card ("2 von 5 erledigt") opens the games menu; it can only be postponed with **Später**, never swiped away, and completes after five rounds a day.

## Lists

Lists are deliberately simple notes, not a to-do app:

- `IListService` covers the use cases: create (`CreateListAsync`), overview with progress (`GetActiveListsAsync`), add (`AddItemAsync`), check/uncheck (`SetItemCheckedAsync`) and finish (`ArchiveListAsync`, sets `IsActive = false`).
- Checking an entry creates an `Event` with `Source = EventSource.List` and `SourceReferenceId = ListItem.Id` (shown in the diary, if `ListDiaryEvents` is on); unchecking removes that event. A failure here is logged but never blocks the check mark.
- Suggestions while typing (`GetItemSuggestionsAsync`, ranked by `ListItemSuggestionRanker`): entries of all lists including finished ones, case-insensitive; texts starting with the input first, then texts with a word starting with it, then other matches; within those the same list type first, then frequency, then most recent use. Casing variants are merged (most common casing wins), entries still open in the current list are skipped, at most five are returned. The page waits 200 ms after the last keystroke and cancels outdated lookups.
- `ListType.Medications` is only a label for a simple note. Recurring items (medication intake, daily routines) will be a separate `ScheduledItem` module; lists have no recurrence.

## Calls

Notes on phone calls as memory aids ([#10](https://github.com/frogsters/Erinnerfant/issues/10)), behind the feature `CallLog` in the `Family` package:

| | Android | iOS (and other platforms) |
|---|---|---|
| Call detection | `AndroidCallLogReader` reads number, cached contact name, duration, direction and time from `CallLog.Calls` (`READ_CALL_LOG`) | none – iOS keeps the call history locked (`UnsupportedCallLogReader.IsSupported == false`) |
| Background check | `CallLogMonitorJobService` (`JobScheduler`): a persisted periodic job every 15 minutes (the Android minimum) plus a one-shot job triggered by call log changes that reacts within about a minute; re-armed after each run and on app start | – |
| Prompt | `AndroidCallNotificationService`: high-importance channel "Telefonate", notification "Telefonat mit Anna – 3 Minuten telefoniert" with the action button **„Worum ging es?“** (`POST_NOTIFICATIONS` on Android 13+) | – |
| Entry | "Anrufe" page: recent calls with a „Worum ging es?“ button each, plus manual entry | "Anrufe" page: manual entry with contact selection |

- `ICallLogService` / `CallLogService` holds the logic and is MAUI-free. `CheckForNewCallAsync` takes the newest *completed conversation* (answered or made, talk time > 0; missed, rejected and unconnected calls are ignored) that ended within the last two hours and has not been processed. It inserts a `CallRecord` with the unique `ExternalCallId` atomically (`INSERT OR IGNORE`), so no call is ever announced twice, even if the periodic and the change-triggered job run at the same time. While notifications are not allowed the call is not recorded and is announced once they are, within the window.
- The contact name is matched to a `Person` by name (trimmed, ignoring case); the user can confirm or change the person on the note page.
- A note is an `Event` with `Source = EventSource.CallLog`, `SourceReferenceId = CallRecord.Id` and the new `Event.PersonId` linking the caller ("Telefonat mit Anna: Sie kommt am Sonntag zum Essen"); the diary shows it as the detail of its call. A second note on the same call updates the event. Manual calls are `CallRecord`s without `ExternalCallId`.
- Notification tap → `MainActivity` (intent action `CallNoteLaunch.Action` with the call id) → `IPendingCallNoteCoordinator` → `AppAccessCoordinator` opens `//CallLogPage/CallNotePage` with voice input started, but only once the shell is shown, the user tier is unlocked and the feature is on. Nothing of this runs in the `App` constructor (#16).
- Permissions are requested on the "Anrufe" page with one button (`ICallPermissionService`). Every path checks them again and exits quietly without them: the background job does nothing, the page offers manual entry. Switching the feature off cancels the background jobs and hides the page. Note for a later Play Store release: `READ_CALL_LOG` is a restricted permission that needs a declaration in the Play Console.

## Places

Places as the basis for later memory aids ([#14](https://github.com/frogsters/Erinnerfant/issues/14)), behind the feature `Places` in the `Family` package. This step only collects data; quizzes on places and the evaluation of driving behavior follow in later issues.

- **One place type:** `Place` with `PlaceSource` (`Manual`, `AutoDetected`, `Vehicle`) and `PlaceStatus` (`Active`, `Suggested`, `Dismissed`), name, optional address, symbol (`PlaceIcon`) and radius. A vehicle is a place without coordinates and with an optional Bluetooth device; a household can have any number of vehicles (e.g. "Golf", "Auto von Anna"), each with its own name and device, and a device belongs to one vehicle only. The single vehicle of earlier versions is such a place already and shows up unchanged in the list.
- **Admin page "Orte"** (`PlacesPage`, `PlaceEditPage`, both in `AdminRoutes` and mapped to `Places` in `FeatureRoutes`): tracking switch with permission flow, retention, suggestions (**Behalten**, **Umbenennen**, **Löschen**), stored places, vehicles. Manual places get name, address (search via the platform geocoder) or the current position, radius (50–500 m) and symbol. Automatically detected places can only be renamed; no coordinate input. The "Autos" section lists all vehicles; **Auto hinzufügen** and a tap on a vehicle open `VehicleEditPage` (`VehicleEditViewModel`, admin tier, feature `Places`) with name, Bluetooth device picker (devices of other vehicles are not offered) and **Löschen**. `IPlaceService` holds these use cases.
- **Tracking** (`IPlaceTrackingService`, MAUI-free): runs only while the feature is on, the per-installation switch is on (`PlaceTrackingSettings` in SQLite, so it is not restored from a backup; off by default) and background location is granted. Otherwise the status is `Off`, `PermissionMissing` or `Unsupported`. `AppAccessCoordinator` syncs it on start and on return from the background; the admin page syncs after every change.
- **Platform abstraction:** `ILocationTrackingPlatformService`, `ILocationPermissionService`, `IBluetoothVehicleMonitor`, `IPlaceGeocoder`, `ICurrentLocationProvider`. Android: `LocationTrackingForegroundService` (foreground service of type `location`, `LocationManager` with the fused provider on Android 12+, otherwise GPS/network; sticky, resumes the tracking after the system restarted it) with the low-importance notification "Ortung ist eingeschaltet"; `AndroidBluetoothVehicleMonitor` listens to ACL connect/disconnect broadcasts. Other platforms register no-op `Unsupported*` services.
- **Adaptive intervals** (`AdaptiveTrackingPolicy`): standing still → `Standby` (every 5 min, 50 m, low power); walking → `Moving` (30 s, 15 m, balanced); in a trip → `Driving` (15 s, 25 m, high accuracy). `MotionClassifier` decides from the positions of the last three minutes.
- **Indicator:** `TrackingStatusBanner` shows the state and the power mode (battery saver, on foot, car) on the start page while tracking and always on the places page; Android additionally shows the permanent notification.
- **Permissions (Android 11+):** first fine/coarse location while in use, then, after a German explanation, background location on the system settings page ("Immer zulassen"); on Android 12+ `BLUETOOTH_CONNECT` for the vehicle's device. The manifest declares `ACCESS_FINE_LOCATION`, `ACCESS_COARSE_LOCATION`, `ACCESS_BACKGROUND_LOCATION`, `FOREGROUND_SERVICE`, `FOREGROUND_SERVICE_LOCATION`, `BLUETOOTH` (up to API 30) and `BLUETOOTH_CONNECT`.
- **Place detection:** raw positions are stored as `LocationSample`s. `StayDetector` finds stays of at least 10 minutes within 100 m; `PlaceLearningService` merges them into `LocationCluster`s (100 m) and records `PlaceVisit`s. A stay inside an existing place counts for it; from the 3rd visit of an unknown cluster an `AutoDetected`/`Suggested` place is created and named by reverse geocoding (`PlaceLabelBuilder`: point of interest, street, district or city), offline "Häufiger Ort 1, 2, …". Deleting a suggestion marks it `Dismissed` and suppresses its cluster, so the area is never suggested again; manual places and the vehicle are deleted, their visits are kept.
- **Vehicle detection:** `IBluetoothVehicleMonitor` watches the devices of all vehicles. A Bluetooth connection to one of them starts a trip at once and `VehicleMatcher` attributes it to that vehicle (`DriveTrip.VehiclePlaceId`); the trip ends when no vehicle device is connected anymore. Without a connected device a trip starts after sustained speed above about 22 km/h on a mostly straight track (`TripDetector`) and ends after three minutes without driving; it belongs to the only vehicle without a device, otherwise it stays unattributed until a device connects. `DriveTrip`s and their samples are stored raw with the measured distance; trips below the plausibility thresholds are not evaluated (see [Proactive Worker](#proactive-worker)); a finished trip counts as a visit of its vehicle, so the diary shows the vehicle's name.
- **Retention:** `RawDataRetentionService` deletes trips and their samples after 12, 24 (default) or 36 months, checked at most once a day; places, clusters and visits are condensed data and are kept.
- Known limits: the tracking does not restart after a device reboot until the app is opened; a Bluetooth device that is already connected when the tracking starts is only noticed at its next connection; a trip stays with the vehicle that started it, even if a second vehicle device connects meanwhile. For a Play Store release, background location needs a declaration in the Play Console.

## Contact Groups

Social contacts with an importance rating ([#18](https://github.com/frogsters/Erinnerfant/issues/18)), behind the feature `Contacts` in the `Family` package. Functional groups (doctors, garages), any evaluation of call behavior and quizzes are not part of this step.

- **Data model:** `SocialContact` (`DeviceContactId` = Android lookup key, unique; `DisplayName`, `Email`, `PhotoUri`, `Group`, `Importance`, `IsActive`, `LastCalledAtUtc`, `CreatedAtUtc`, `UpdatedAtUtc`) and its `ContactPhoneNumber`s in their own table with an indexed `MatchKey`. `ContactGroup` has the three social groups `Family`, `Friends`, `Acquaintances`; `Group` is `null` until the caregiver assigns one. `ContactImportance` has exactly three levels: `Unmarked` (no icon), `Star`, `Heart`. Both tables are added to existing databases on first start.
- **Importance stays internal:** it is shown only as an icon (star, heart; a dash in the selection for "unmarked"), announced by name for screen readers, and only sets how soon a reminder appears. No number, interval or rating text is ever shown.
- **Sync** (`IContactSyncService`): reads the address book via `IDeviceContactReader` (Android: `ContactsContract` with `READ_CONTACTS`, requested on the contacts page via `IContactPermissionService`; other platforms register `Unsupported*` no-ops). New contacts are imported without group and unmarked; changed name, numbers, e-mail or photo are updated. A contact missing from the address book is **marked inactive, never deleted** – it keeps its group and rating and is reactivated unchanged when it comes back. The sync runs when the caregiver opens the page (if access is granted) and with **Jetzt abgleichen**.
- **Admin page "Kontakte"** (`ContactsPage`, `ContactEditPage`, both in `AdminRoutes` and mapped to `Contacts` in `FeatureRoutes`): contacts per group, a name search for contacts without a group (`ContactSearch`, at most 30 at once), inactive contacts grayed out with "Kontakt nicht mehr vorhanden". The edit page sets the group and the icon rating (`IContactService`); only inactive contacts can be removed for good, after a confirmation.
- **Last call (link to [#10](https://github.com/frogsters/Erinnerfant/issues/10)):** `IContactCallTracker` moves `LastCalledAtUtc` forward whenever `CallLogService` sees conversations (background check, call list, tracked calls, manual notes). Numbers are compared with `PhoneNumberMatcher` (formatting, `+43`/`0043`/`0` prefixes ignored; indexed lookup by the last seven digits, then a suffix comparison); calls without a usable number match a contact only by a unique name. The update is atomic and never moves backwards. After a sync and before reminders (at most hourly) the stored calls of the last year and the latest 500 call log entries are taken into account. Missed calls do not count.
- **Gentle reminders** (`IContactReminderService`, `ContactReminderPolicy`): only active contacts in a group. Internal cadence: heart after one week, star after two weeks, unmarked after four weeks since the last call (or since the import if never called). Due contacts become proactive cards through the proactive worker (`ContactReminderCardProducer`, see [Proactive Worker](#proactive-worker)); the time is put in words ("einer Woche" … "längerer Zeit"), never pressure ("Ruf doch mal wieder an.").

## Help Button

A large red **Hilfe rufen** button on the start page for seniors who got lost or need help ([#21](https://github.com/frogsters/Erinnerfant/issues/21)), behind the feature `EmergencyHelp` in the `Base` package (on by default). It sits as a sticky strip flush beneath the start page header, above all scrolling content (see [Start Page](#start-page)).

- **Undo first:** a tap starts a countdown ("Hilferuf wird in 5 Sekunden gesendet.") with a large **Abbrechen** button. Cancelling sends nothing and calls nobody. The window comes from `EmergencyOptions.UndoWindow` (5 s) and runs against the injected `TimeProvider`, so tests drive it without waiting. Further taps while a request runs are ignored. `EmergencyHelpViewModel` holds the steps (`Idle`, `Countdown`, `Sending`, `Done`); the page reads the countdown and the confirmation aloud for screen readers.
- **Locate:** `IEmergencyLocationProvider` never asks for permissions and never throws.
  - **Android** (`AndroidEmergencyLocationProvider`): asks the `LocationManager` for a fresh fix (fused provider on Android 12+, otherwise GPS or network) for at most `EmergencyOptions.LocationTimeout` (10 s), otherwise takes the newest last known position of the fused, GPS and network providers. Last known positions are also available with the screen off, and stay fresh while the place tracking ([#14](https://github.com/frogsters/Erinnerfant/issues/14)) runs. Without location permission the request goes out without a position.
  - **iOS and other platforms** (`MauiEmergencyLocationProvider`): a fresh position can only be requested while the app is in the foreground, which it is right after the tap; in the background iOS only offers the last known position. Background refresh is deliberately not used.
- **Notify all admins:** `IEmergencyAlertDispatcher` addresses every `Person` with `PersonRole.Admin`, stores an `EmergencyAlertRecord` (time, position with accuracy and age, recipients, status, whether a call followed) in SQLite **before** sending, and hands it to the push backend (`IEmergencyPushClient`, `HttpEmergencyPushClient`: JSON `POST emergency/alerts` with recipients, position and a map link; HTTPS only, `EmergencyPushOptions`). The result is `Sent`, `QueuedOffline` (no backend, no internet, backend temporarily unavailable), `NoRecipients` or `Failed`; nothing ever throws into the UI. Requests kept offline are sent again when the start page is opened, if they are at most one hour old (`QueuedAlertLifetime`).
- **No push backend yet:** like the AI module, `EmergencyPushOptions.BaseAddress` is not configured in `MauiProgram`, so for now every help request ends as `QueuedOffline` and is only stored on the device; the senior is told honestly that it could not be sent yet. The admin page shows the same note. Once the backend exists, setting its address activates the delivery without code changes in callers.
- **Optional call:** in the admin tier, the settings tile **Notfall** or **PIN & Personen → Hilfe-Knopf einrichten** (`EmergencySettingsPage`, in `AdminRoutes`, mapped to `EmergencyHelp` in `FeatureRoutes`) shows who is notified and sets the first emergency contact (name, phone number validated and normalized by `EmergencyPhoneNumber`) and the switch **Ersten Notfallkontakt automatisch anrufen** (off by default, needs a number). When on, `IEmergencyDialer` calls after the request was dispatched: Android places the call directly with `CALL_PHONE` (requested when the switch is turned on) or opens the dialer with the number if the permission was denied; other platforms open the system dialer via MAUI `PhoneDialer`, which asks once more.
- **Colors:** the palettes have their own help button colors (`Emergency`, `OnEmergency`, `EmergencyPressed`, `EmergencyStroke`): white on red with at least 4.5:1 (7:1 in high contrast) and an outline that stays visible against the page; they are part of `PaletteContrastRules` and kept unchanged by Material You.

## Security

Two tiers keep the daily use by the senior apart from the administration by family members or caregivers ([#13](https://github.com/frogsters/Erinnerfant/issues/13), [#12](https://github.com/frogsters/Erinnerfant/issues/12)):

| | User tier (senior) | Admin tier (caregiver) |
|---|---|---|
| Sees | Start (Hilfe-Knopf, Tagebuch-Widget), Tagebuch, Protokoll, Termine, Listen, Anrufe | additionally Einstellungen with the tiles Darstellung, PIN & Personen, Notfall (Hilfe-Knopf), Kontakte, Orte, Hinweise, Funktionen, Kioskmodus, Einrichtung |
| Unlock | none, or optional app lock: fingerprint/face first, user PIN as fallback | admin PIN only – **never** biometrics |
| Entry | – | "Betreuer-Zugang" at the bottom of the menu; on first use it guides through creating the admin PIN |
| Locked again | – | "Betreuer-Modus beenden", or automatically when the app goes to the background |

- `Person.Role` (`PersonRole.User` / `PersonRole.Admin`, default `User`) marks family members and caregivers; existing databases get the column with `User` for everyone. The role describes a person and prepares the later remote family access; on the device the admin tier always requires the admin PIN.
- `ISecurityService` stores the admin PIN and the optional user PIN separately as salted PBKDF2-SHA256 hashes (`IPinHasher`, constant-time comparison) in `SecureStorage` (`ISecureKeyValueStore`), never in plain text, preferences or SQLite. Both PINs have exactly four digits and must differ. After five wrong attempts a PIN is locked for 30 seconds. The encrypted values are excluded from Android backups, because their keystore keys cannot be restored.
- `IAdminSessionService` holds the in-memory caregiver session (starts locked, `Lock(AdminLockReason)`); it deliberately does not depend on `IBiometricAuthService`.
- `IUserLockService` locks the user tier on start and on return from the background while a user PIN exists; biometric unlock (`IBiometricAuthService`: Android `BiometricPrompt` on Android 9+, iOS `LAContext`) can only be enabled with a user PIN as fallback, and every failed, canceled or unavailable prompt falls back to it.
- `AdminRoutes` lists the admin pages. The menu hides them, `AppAccessCoordinator` cancels any Shell navigation to them while the admin tier is locked and leaves them when it gets locked; the security and people view models check the session again. New admin pages (e.g. medication or appointment settings) only need to be added to `AdminRoutes`.

## Elephant Tamagotchi

Gamification layer of [#31](https://github.com/frogsters/Erinnerfant/issues/31) on top of the start page header (`Services/Gamification/`, MAUI-free and unit-tested).

- **Feeding** (`ITamagotchiService`/`TamagotchiService`): a rolling window of 48 hours (`TamagotchiOptions`) over four sources of the data pool and the game history: calls with known contacts that count as contacted (minimum call length, no missed or excluded calls), scorable place visits and trips, diary events except imported calendar entries, and minutes of game rounds. Scores, accuracy and errors are never read. Sources whose feature is off or which could not be read neither feed nor starve the elephant.
- **Mood** (`TamagotchiMoodCalculator`): each source is filled up to its target (2 calls, 2 places, 2 diary entries, 20 minutes); the average is the fulfillment. `Happy` from 65 % or with two fully fed sources, `Sad` from 25 %, `Angry` below; with `TamagotchiAllowGrumpyMood` off the lowest mood is `Sad`.
- **Header** (`DashboardHeaderLayout`, `DashboardTamagotchiViewModel`): only when `ShowTamagotchi` is on and the normal view is shown (never with the simple view or high contrast). `TamagotchiHeaderBackdropView` draws the theme-aware sky with a meadow or desert horizon and a subtle mood hint, the weather moves beside the clock and `ElephantMascotView` draws the elephant on a canvas with safe margins (`ElephantGeometry`; tests prove that no animation frame of any mood leaves it) (happy with lifted trunk and heart, sad with drooping ears and "z", grumpy with comic brows and steam). It trots in from the right (800 ms, cubic out), then dances, sighs or stomps gently; with reduced motion it rests in its pose, and it stops moving while the header is collapsed or the page is left.
- **Feed overview**: a tap on the elephant opens a card at the top of the start page with the four sources, their progress and encouraging words.
- **Settings** (Darstellung): show the elephant (default on), landscape Wiese/Wüste, grumpy mood allowed or capped at sad.

## Key Figures

Admin dashboard of [#32](https://github.com/frogsters/Erinnerfant/issues/32) (`Services/Metrics/`, `AdminDashboardPage`, PIN-protected tile **Kennzahlen** in the settings).

- The five periods sit side by side in one row directly above the curve (`FlexLayout`, compact captions "7 T", "1 M", "3 M", "1 J", "3 J", full names for screen readers).
- `IAdminMetricsService`/`AdminMetricsService` reads the data pool and the game history with the same rules as the elephant; `MetricAggregator` splits the period into points: 7 days and 1 month daily, 3 months weekly (Monday to Sunday), 1 year and 3 years monthly.
- Key figures: calls with known contacts, places & trips, diary entries, play time in minutes and overall activity in percent (the elephant's targets scaled to each point).
- `MetricLineChartView` draws a smooth curve with a soft area, value guides and labels in the theme colors (high contrast included); sum and average of the period are shown beneath the title, and an empty state explains when no history exists yet.

## Kiosk Mode

Optional kiosk mode for a dedicated senior phone ([#30](https://github.com/frogsters/Erinnerfant/issues/30)). Both parts are **off by default** and live in the admin tier (settings tile **Kioskmodus**), so the admin PIN guards every switch.

- **Im Kioskmodus starten** (`settings.startInKioskMode`): when the main activity resumes, `IKioskService` calls `Activity.StartLockTask()` if `ActivityManager.LockTaskModeState` is `None`. Without a device owner this is Android screen pinning ("App anheften"): Android asks once to confirm, then Home and Recents are blocked. Unpinning: hold Back and Recents together (with gesture navigation: swipe up from the bottom and hold). Recommended on the device: *Einstellungen → Sicherheit → App anheften → Vor dem Loslösen nach PIN fragen*.
- **No repeated prompts:** at most one automatic attempt per app session. If the user declines or unpins, Erinnerfant only asks again on the next app start or via **Kioskmodus jetzt starten**; **Kioskmodus jetzt beenden** unpins right away. Every platform call is guarded and logged; nothing crashes when screen pinning is turned off in the system.
- **Other apps:** Android does not start other apps while one is pinned. Phone calls (contacts, help button, emergency contact), map navigation and the home app settings therefore end the pinning briefly (`IKioskService.PrepareForExternalApp`), and it is offered again when Erinnerfant returns.
- **Als Startbildschirm (Launcher) erlauben** (`settings.enableHomeLauncher`): `AndroidManifest.xml` declares `.KioskLauncherAlias`, an `activity-alias` of `MainActivity` with `MAIN` + `HOME` + `DEFAULT`, `android:enabled="false"` and `android:exported="true"`. Normal installs therefore never see the "choose home app" picker. The setting enables or disables the alias with `PackageManager.SetComponentEnabledSetting` (and re-aligns it on start); **Standard-Startbildschirm wählen** opens `Settings.ActionHomeSettings`. When the setting is turned off, Android returns to the previous launcher.
- `MainActivity` has the fixed Java name `at.erinnerfant.app.MainActivity` (the alias target) and `LaunchMode.SingleTask`, so the home button returns to the running instance instead of creating a second one. Changing the Java name in 1.10.0 may remove an existing home screen icon once; add it again from the app drawer.
- Layering: `IKioskService`/`KioskService` (session rules, unit-tested) on `IKioskPlatform` (`AndroidKioskPlatform`, `UnsupportedKioskPlatform` elsewhere).

## Feature Flags

Feature activation per installation ([#15](https://github.com/frogsters/Erinnerfant/issues/15)):

- `FeatureCatalog` (in `Services/Features/`) is the single source of truth: four packages with their features and defaults. Keys are constants in `FeaturePackageNames` and `FeatureNames`; they are stored in the database and must never change.

  | Package | Features | Default |
  |---------|----------|---------|
  | `Base` (Basis) | `DailyLog`, `Diary`, `Appointments`, `Lists`, `VoiceInput`, `EmergencyHelp` | on |
  | `MemoryPlus` (Gedächtnis-Plus) | `ListRecallEvents` (constant `ListDiaryEvents`), `Games` | on |
  | `Family` (Familie) | `DeviceCalendar`, `CallLog`, `Places`, `Contacts` | on |
  | `AiHelper` (KI-Helfer) | `AiGenerateQuestions`, `AiSimplifyText`, `AiImproveSpeech`, `AiOcr` | **off** |

  The former spaced recall (`Recall`) was removed with [#19](https://github.com/frogsters/Erinnerfant/issues/19). Its stored flag and the `RecallTask` table of older databases are left untouched but no longer read.

- `FeaturePackage` (`Id`, unique `Name`, `IsEnabled`, `Features`) and `FeatureFlag` (`Id`, unique `Name`, `IsEnabled`, `PackageId`) are SQLite tables, added to existing databases on first start. On every start `FeatureFlagService.InitializeAsync` adds missing catalog entries with their defaults and keeps the admin's earlier choices.
- `IFeatureFlagService.IsEnabled(featureName)` is synchronous and served from an in-memory snapshot, so view models and XAML can ask it on the UI thread; until the stored switches are loaded the catalog defaults apply. A feature is enabled when its flag is on, its package is on and the installation is entitled to the package. Unknown features are disabled. `FlagsChanged` lets menu, start page and route guard react immediately.
- `SetPackageEnabledAsync` switches a package together with all its features; `SetFeatureEnabledAsync` switches a single feature. Both are used by the admin-only page **Funktionen** (`FeatureSettingsPage`, listed in `AdminRoutes`).
- `FeatureRoutes` maps pages to features. The menu, the bottom navigation bar and the start page hide pages of disabled features (the diary widget follows `Diary`), `AppAccessCoordinator` blocks navigation to them and leaves them when their feature is switched off. Services check their own features (`ListDiaryEvents` in `ListService`, `DeviceCalendar` in `CalendarService`, `CallLog` in `CallLogService` and the background job, `Places` in `PlaceTrackingService`, `Contacts` in `ContactSyncService` and `ContactReminderService`, `VoiceInput` in `VoiceInputViewModel`). Switching a feature off only hides it; stored data is kept.
- `IPackageEntitlementProvider` is the licensing hook per package. The MVP's `LocalPackageEntitlementProvider` entitles everything; a later license key or monthly flat-rate subscription (planned for `AiHelper`, no per-token billing) only needs a new implementation, no change in callers.
- New features: add a constant to `FeatureNames`, put it into a package in `FeatureCatalog`, add its German name to `FeaturePresentation` / `AppResources.resx` and, for pages, map the route in `FeatureRoutes`.

## AI Module

The AI helpers live in `Services/Ai/` and are prepared, not yet active:

- **Backend-only:** the app never talks to an external AI provider. `IAiService` sends requests through `IAiBackendClient` to our own ASP.NET Core backend (`AiBackendOptions.BaseAddress`, HTTPS only), which holds the provider credentials and calls the provider. No provider keys are on the device, and the provider can change without an app update.
- `IAiService` offers `CheckAvailabilityAsync`, `GenerateRecallQuestionsAsync`, `SimplifyTextAsync`, `ImproveSpeechTranscriptAsync` and `ExtractTextFromImageAsync`. Every call returns an `AiResult<T>` with `AiServiceStatus` (`Success`, `Disabled`, `Offline`, `Unavailable`, `Error`), `Value` and a localized `ErrorMessage`; it never throws, so callers simply fall back to the AI-free behavior.
- `NoOpAiService` is the registered stub. It checks in this order: the `AiHelper` package and the requested feature (off by default → `Disabled`), internet access via `IConnectivityChecker` (MAUI `Connectivity`, → `Offline`) and the backend's health endpoint via `HttpAiBackendClient` (not configured or unreachable → `Unavailable`). It does not process anything yet; unexpected errors are logged and reported as `Error`.
- No backend is configured in `MauiProgram` yet. Once it exists, a real `IAiService` implementation replaces the stub in DI; callers stay unchanged.

## Workflow

- Every larger change starts with a GitHub issue; commits reference it (`Refs #N`, `Closes #N`).
- Until the first release, small commits go directly to `main`. After the first release we switch to feature branches and pull requests.

## Roadmap

Planned work is tracked in the [GitHub issues](https://github.com/frogsters/Erinnerfant/issues). Next up: the Erinnerfant backend that delivers help requests to the family's devices, more games on the shared data pool of the diary (#26), memory aids built on the collected places, functional contact groups (doctors, garages), the `ScheduledItem` module for recurring items such as medication times and daily routines, and building and verifying the iOS app on a Mac incl. EventKit calendar access (#6). Later features are listed in [CONCEPT.md](CONCEPT.md).
