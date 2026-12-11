# Erinnerfant

Cross-platform .NET MAUI app for seniors with mild forgetfulness: log what happened today, recall it the next day and keep upcoming appointments in view.

The full product concept (vision, target group, MVP scope, data model, later features) is in **[CONCEPT.md](CONCEPT.md)** and is the reference for all work in this repository.

## Features

- Initial setup with the user's name
- Daily event log ("Was war heute wichtig?") – text or German speech input
- Spaced recall: logged events are asked again after 1, 3, 7, 14, 30 and 60 days
- Upcoming appointments from the device calendar (Android) plus locally stored ones
- Simple lists (shopping, packing, tasks, errands, medications, other): add entries by text or voice, check them off with a large check mark; checked entries stay visible (struck through) until the list is finished. Finished lists are hidden, never deleted. Every checked entry becomes an event for spaced recall ("Einkauf: Milch erledigt").
- Senior-friendly UI: flyout menu, large touch targets, calm card design
- Settings: theme (light/dark/system), contrast (normal/high, WCAG AA/AAA) and text size (normal/large/extra large), applied live and saved

## Tech Stack

- .NET 10 (LTS) + .NET MAUI 10 (Android, iOS)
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

## Project Structure

| Folder | Purpose |
|--------|---------|
| `Models/` | Domain entities (`Person`, `Event`, `Appointment`, `RecallTask`, `List`, `ListItem`, `ListType`) |
| `Data/` | Persistence: `ISqliteConnectionProvider` (one connection, creates/upgrades all tables), `IDatabaseService`, `IListRepository` |
| `Services/` | App services behind interfaces (lists, recall, speech, calendar, navigation, dialogs, routes) |
| `ViewModels/` | MVVM logic; all derive from `ViewModelBase` (busy state, error handling) |
| `Views/` | XAML pages, no logic beyond binding |
| `Resources/Strings/` | `AppResources.resx` – all German UI texts |
| `Resources/Styles/` | `Styles.xaml` – central styles; colors and font sizes are `DynamicResource` |
| `Resources/Themes/` | Four palettes (light/dark × normal/high contrast) and base font sizes, swapped at runtime by `ThemeService` |
| `Resources/Fonts/` | Material Icons (Outlined, Apache-2.0, see `licenses/`) |
| `Resources/AppIcon/`, `Resources/Splash/` | Elephant logo (white on `#1D5BBF`) as SVG: adaptive app icon and splash screen |
| `Controls/` | Reusable controls (`FlyoutMenu`, `ActionCard`) |
| `tests/Erinnerfant.Tests/` | xUnit tests for MAUI-free logic incl. services and SQLite repositories on a temporary database (source files are linked from the app) |
| `Platforms/` | Platform entry points (Android; iOS/Mac Catalyst planned) |

## Conventions

- Coding style is defined in [`.editorconfig`](.editorconfig) (file-scoped namespaces, `_camelCase` private fields, `I` prefix for interfaces, `Async` suffix).
- Services are registered in `MauiProgram.cs` against interfaces and injected via constructors.
- UI texts live only in `AppResources.resx`; XAML uses `{x:Static strings:AppResources.Key}`. After adding a key, regenerate `AppResources.Designer.cs` (Visual Studio / Rider do this automatically).
- Pages use named styles from `Styles.xaml` instead of local sizes and colors; never `StaticResource` for palette colors or font sizes.
- New palette colors must be added to all four `Resources/Themes/*.xaml`; `PaletteContrastTests` checks the contrast.
- Comments only where the code is not self-explanatory.
- Database schema changes go through the model classes: `SqliteConnectionProvider` calls `CreateTableAsync` for every table, which adds new tables and columns to existing databases. Enum values are stored as integers, so new members are appended only.
- `Models`, `Data` and the domain services must stay MAUI-free so they can be tested.

## Lists

Lists are deliberately simple notes, not a to-do app:

- `IListService` covers the use cases: create (`CreateListAsync`), overview with progress (`GetActiveListsAsync`), add (`AddItemAsync`), check/uncheck (`SetItemCheckedAsync`) and finish (`ArchiveListAsync`, sets `IsActive = false`).
- Checking an entry creates an `Event` with `Source = EventSource.List` and `SourceReferenceId = ListItem.Id` and schedules its recall; unchecking removes that event and its recall tasks. A failure here is logged but never blocks the check mark.
- `ListType.Medications` is only a label for a simple note. Recurring items (medication intake, daily routines) will be a separate `ScheduledItem` module; lists have no recurrence.

## Workflow

- Every larger change starts with a GitHub issue; commits reference it (`Refs #N`, `Closes #N`).
- Until the first release, small commits go directly to `main`. After the first release we switch to feature branches and pull requests.

## Roadmap

Planned work is tracked in the [GitHub issues](https://github.com/frogsters/Erinnerfant/issues). Next up: the `ScheduledItem` module for recurring items such as medication times and daily routines, and building and verifying the iOS app on a Mac incl. EventKit calendar access (#6). Later features are listed in [CONCEPT.md](CONCEPT.md).
