using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Media;
using Erinnerfant.Data;
using Erinnerfant.Resources;
using Erinnerfant.Services;
using Erinnerfant.Services.Accessibility;
using Erinnerfant.Services.Ai;
using Erinnerfant.Services.Apps;
using Erinnerfant.Services.Calendar;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Clock;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.HomeWidgets;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Demo;
using Erinnerfant.Services.Diagnostics;
using Erinnerfant.Services.Diagnostics.Maui;
using Erinnerfant.Services.Diary;
using Erinnerfant.Services.Emergency;
using Erinnerfant.Services.Emergency.Maui;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Gamification;
using Erinnerfant.Services.Home;
using Erinnerfant.Services.Home.Maui;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Links;
using Erinnerfant.Services.Links.Maui;
using Erinnerfant.Services.Lists;
using Erinnerfant.Services.News;
using Erinnerfant.Services.News.Maui;
using Erinnerfant.Services.Matching;
using Erinnerfant.Services.Metrics;
using Erinnerfant.Services.Navigation;
using Erinnerfant.Services.Navigation.Maui;
using Erinnerfant.Services.Network;
using Erinnerfant.Services.Network.Maui;
using Erinnerfant.Services.Notifications;
using Erinnerfant.Services.Phone;
using Erinnerfant.Services.Galleries;
using Erinnerfant.Services.Knowledge;
using Erinnerfant.Services.Photos;
using Erinnerfant.Services.Photos.Maui;
using Erinnerfant.Services.Places;
using Erinnerfant.Services.Places.Maui;
using Erinnerfant.Services.Proactive;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Quiz.Maui;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Security.Maui;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Settings.Maui;
using Erinnerfant.Services.Speech;
using Erinnerfant.Services.Theming;
using Erinnerfant.Services.Theming.Maui;
using Erinnerfant.Services.Threading;
using Erinnerfant.Services.Threading.Maui;
using Erinnerfant.Services.Weather;
using Erinnerfant.ViewModels;
using Erinnerfant.Views;
using Microsoft.Extensions.Logging;
using SkiaSharp.Views.Maui.Controls.Hosting;

namespace Erinnerfant;

/// <summary>
/// Configures the MAUI app: logging, services, view models and pages.
/// </summary>
public static class MauiProgram
{
    /// <summary>Creates and configures the <see cref="MauiApp"/>.</summary>
    public static MauiApp CreateMauiApp()
    {
        var crashLog = new CrashLog(Path.Combine(FileSystem.AppDataDirectory, CrashLog.DefaultFileName), TimeProvider.System);
        CrashHandlers.Install(crashLog);

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseSkiaSharp()
            .ConfigureFonts(fonts => fonts.AddFont("MaterialIconsOutlined-Regular.otf", Icons.FontAlias));
#if ANDROID
        builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<Controls.TaskSwipeHost, Platforms.Android.Controls.TaskSwipeHostHandler>());
#endif

#if DEBUG
        builder.Logging.AddDebug();
        builder.Logging.SetMinimumLevel(LogLevel.Debug);

        // Fail fast on unresolvable constructor parameters and lifetime mismatches in the whole DI graph.
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        }));
#endif

        // Services
        builder.Services.AddSingleton(crashLog);
        builder.Services.AddSingleton(new DatabaseOptions(Path.Combine(FileSystem.AppDataDirectory, DatabaseOptions.DefaultFileName)));
        builder.Services.AddSingleton<ISqliteConnectionProvider, SqliteConnectionProvider>();
        builder.Services.AddSingleton<IDatabaseService, DatabaseService>();
        builder.Services.AddSingleton<IPersonRepository, PersonRepository>();
        builder.Services.AddSingleton<IListRepository, ListRepository>();
        builder.Services.AddSingleton<IFeatureFlagRepository, FeatureFlagRepository>();
        builder.Services.AddSingleton<IPackageEntitlementProvider, LocalPackageEntitlementProvider>();
        builder.Services.AddSingleton<IFeatureFlagService, FeatureFlagService>();
        builder.Services.AddSingleton<ICalendarService, CalendarService>();
#if ANDROID
        builder.Services.AddSingleton<IDeviceCalendarSource, Platforms.Android.Services.AndroidDeviceCalendarSource>();
#else
        builder.Services.AddSingleton<IDeviceCalendarSource, UnsupportedDeviceCalendarSource>();
#endif
        builder.Services.AddSingleton<ICallRecordRepository, CallRecordRepository>();
#if ANDROID
        builder.Services.AddSingleton<Platforms.Android.Services.AndroidCallDetectionAccess>();
        builder.Services.AddSingleton<ICallDetectionAccess>(services => services.GetRequiredService<Platforms.Android.Services.AndroidCallDetectionAccess>());
        builder.Services.AddSingleton<ICallLogSource, Platforms.Android.Services.AndroidCallLogSource>();
        builder.Services.AddSingleton<Platforms.Android.Services.AndroidCallNotificationService>();
        builder.Services.AddSingleton<ICallNotificationService>(services => new CallNoteReminderService(
            services.GetRequiredService<Platforms.Android.Services.AndroidCallNotificationService>(),
            services.GetRequiredService<ICardService>(),
            services.GetRequiredService<ISettingsService>(),
            services.GetRequiredService<ILogger<CallNoteReminderService>>()));
        builder.Services.AddSingleton<IAppTonePlayer, Platforms.Android.Services.AndroidAppTonePlayer>();
        builder.Services.AddSingleton(HapticFeedback.Default);
        builder.Services.AddSingleton<IGentleHapticsService, Platforms.Android.Services.AndroidGentleHapticsService>();
#else
        // iOS reports no calls to apps: calls are entered manually there.
        builder.Services.AddSingleton<ICallDetectionAccess, UnsupportedCallDetectionAccess>();
        builder.Services.AddSingleton<ICallLogSource, UnsupportedCallLogSource>();
        builder.Services.AddSingleton<UnsupportedCallNotificationService>();
        builder.Services.AddSingleton<ICallNotificationService>(services => new CallNoteReminderService(
            services.GetRequiredService<UnsupportedCallNotificationService>(),
            services.GetRequiredService<ICardService>(),
            services.GetRequiredService<ISettingsService>(),
            services.GetRequiredService<ILogger<CallNoteReminderService>>()));
        builder.Services.AddSingleton<IAppTonePlayer, UnsupportedAppTonePlayer>();
        builder.Services.AddSingleton<IGentleHapticsService, UnsupportedGentleHapticsService>();
#endif
        builder.Services.AddSingleton<ICallTrackingStore, Services.Calls.Maui.PreferencesCallTrackingStore>();
        builder.Services.AddSingleton<ICallHistory, CallHistory>();
        builder.Services.AddSingleton<IMissedCallNoticeStore, Services.Calls.Maui.PreferencesMissedCallNoticeStore>();
        builder.Services.AddSingleton<IMissedCallNoticeService, MissedCallNoticeService>();
        builder.Services.AddSingleton<ICallTracker, CallTracker>();
        builder.Services.AddSingleton<IPlaceRepository, PlaceRepository>();
        builder.Services.AddSingleton<ILocationHistoryRepository, LocationHistoryRepository>();
        builder.Services.AddSingleton<IPlaceTrackingSettingsStore, PlaceTrackingSettingsStore>();
#if ANDROID
        builder.Services.AddSingleton<ILocationTrackingPlatformService, Platforms.Android.Services.Places.AndroidLocationTrackingPlatformService>();
        builder.Services.AddSingleton<ILocationPermissionService, Platforms.Android.Services.Places.AndroidLocationPermissionService>();
        builder.Services.AddSingleton<IBluetoothVehicleMonitor, Platforms.Android.Services.Places.AndroidBluetoothVehicleMonitor>();
#else
        // Background location tracking is only built for Android so far.
        builder.Services.AddSingleton<ILocationTrackingPlatformService, UnsupportedLocationTrackingPlatformService>();
        builder.Services.AddSingleton<ILocationPermissionService, UnsupportedLocationPermissionService>();
        builder.Services.AddSingleton<IBluetoothVehicleMonitor, UnsupportedBluetoothVehicleMonitor>();
#endif
        builder.Services.AddSingleton(Geocoding.Default);
        builder.Services.AddSingleton(Geolocation.Default);
        builder.Services.AddSingleton<IPlaceGeocoder, MauiPlaceGeocoder>();
        builder.Services.AddSingleton<ICurrentLocationProvider, MauiCurrentLocationProvider>();
#if ANDROID
        builder.Services.AddSingleton<IKioskPlatform, Platforms.Android.Services.AndroidKioskPlatform>();
#else
        builder.Services.AddSingleton<IKioskPlatform, UnsupportedKioskPlatform>();
#endif
        builder.Services.AddSingleton<IKioskService, KioskService>();

        // Own status bar at the very top while the kiosk mode is active (#50).
#if ANDROID
        builder.Services.AddSingleton<IKioskStatusProvider, Platforms.Android.Services.AndroidKioskStatusProvider>();
        builder.Services.AddSingleton<Platforms.Android.Services.AndroidKioskStatusBar>();
#else
        builder.Services.AddSingleton<IKioskStatusProvider, UnsupportedKioskStatusProvider>();
#endif
        builder.Services.AddSingleton<IKioskStatusService, KioskStatusService>();

        // Quick-launch apps of the start page (#38): installed launcher apps, started kiosk-aware.
#if ANDROID
        builder.Services.AddSingleton<IInstalledAppCatalog, Platforms.Android.Services.Apps.AndroidInstalledAppCatalog>();
        builder.Services.AddSingleton<IExternalAppPlatform, Platforms.Android.Services.Apps.AndroidExternalAppPlatform>();
#else
        builder.Services.AddSingleton<IInstalledAppCatalog, UnsupportedInstalledAppCatalog>();
        builder.Services.AddSingleton<IExternalAppPlatform, UnsupportedExternalAppPlatform>();
#endif
        builder.Services.AddSingleton<IExternalAppLauncher, ExternalAppLauncher>();
        builder.Services.AddSingleton<IExternalAppPolicy, KioskExternalAppPolicy>();
        builder.Services.AddSingleton(Map.Default);
        builder.Services.AddSingleton<IMapLauncher, MauiMapLauncher>();
        builder.Services.AddSingleton(Browser.Default);
        builder.Services.AddSingleton<IWebLinkLauncher, MauiWebLinkLauncher>();
        builder.Services.AddSingleton<IDocumentViewer, DocumentViewer>();
        builder.Services.AddSingleton(Launcher.Default);
        builder.Services.AddSingleton<IEmailLauncher, MauiEmailLauncher>();

        // The start page weather sends only a coarse position to Open-Meteo, which needs no API key (issue #29).
        builder.Services.AddSingleton(new WeatherOptions());
        builder.Services.AddSingleton<IWeatherService>(services => new OpenMeteoWeatherService(
            new HttpClient(),
            services.GetRequiredService<WeatherOptions>(),
            services.GetRequiredService<ICurrentLocationProvider>(),
            services.GetRequiredService<ILocationPermissionService>(),
            services.GetRequiredService<TimeProvider>(),
            services.GetRequiredService<ILogger<OpenMeteoWeatherService>>()));
        builder.Services.AddSingleton(new PlaceDetectionOptions());
        builder.Services.AddSingleton(new DrivingDetectionOptions());
        builder.Services.AddSingleton<IPlaceLearningService, PlaceLearningService>();
        builder.Services.AddSingleton<IDriveTripRecorder, DriveTripRecorder>();
        builder.Services.AddSingleton<IRawDataRetentionService, RawDataRetentionService>();
        builder.Services.AddSingleton<IPlaceTrackingService, PlaceTrackingService>();
        builder.Services.AddSingleton<IPlaceService, PlaceService>();
        builder.Services.AddSingleton<IContactRepository, ContactRepository>();
#if ANDROID
        builder.Services.AddSingleton<IDeviceContactReader, Platforms.Android.Services.Contacts.AndroidDeviceContactReader>();
        builder.Services.AddSingleton<IContactPermissionService, Platforms.Android.Services.Contacts.AndroidContactPermissionService>();
        builder.Services.AddSingleton<IDeviceContactWriter, Platforms.Android.Services.Phone.AndroidDeviceContactWriter>();
#else
        // The address book integration is only built for Android so far.
        builder.Services.AddSingleton<IDeviceContactReader, UnsupportedDeviceContactReader>();
        builder.Services.AddSingleton<IContactPermissionService, UnsupportedContactPermissionService>();
        builder.Services.AddSingleton<IDeviceContactWriter, UnsupportedDeviceContactWriter>();
#endif
        builder.Services.AddSingleton<IPhonebookCacheRepository, PhonebookCacheRepository>();
#if ANDROID
        builder.Services.AddSingleton<IDeviceContactChangeReader, Platforms.Android.Services.Contacts.AndroidDeviceContactChangeReader>();
#else
        builder.Services.AddSingleton<IDeviceContactChangeReader, UnsupportedDeviceContactChangeReader>();
#endif
        builder.Services.AddSingleton<IPhonebookService>(services => new PhonebookService(
            services.GetRequiredService<IDeviceContactReader>(),
            services.GetRequiredService<IDeviceContactWriter>(),
            services.GetRequiredService<IContactPermissionService>(),
            services.GetRequiredService<IPhonebookCacheRepository>(),
            services.GetRequiredService<IDeviceContactChangeReader>(),
            services.GetRequiredService<ILogger<PhonebookService>>()));
        builder.Services.AddSingleton<IPendingDialCoordinator, PendingDialCoordinator>();
        builder.Services.AddSingleton<IContactCallTracker, ContactCallTracker>();
        builder.Services.AddSingleton<IContactReminderService, ContactReminderService>();
        builder.Services.AddSingleton<IContactCacheService, ContactCacheService>();
        builder.Services.AddSingleton<IContactService, ContactService>();
        builder.Services.AddSingleton<IContactFavoritesService, ContactFavoritesService>();
        builder.Services.AddSingleton<IContactBookService, ContactBookService>();
        builder.Services.AddSingleton<IContactSyncService, ContactSyncService>();
        builder.Services.AddSingleton<ICallbackSuggestionService, CallbackSuggestionService>();
        builder.Services.AddTransient<DefaultDialerHintViewModel>();
        builder.Services.AddSingleton<ICallLogService, CallLogService>();
        builder.Services.AddSingleton<IPendingCallNoteCoordinator, PendingCallNoteCoordinator>();

        // Help button: no push backend exists yet, so help requests are kept on the device as QueuedOffline.
        builder.Services.AddSingleton(new EmergencyOptions());
        builder.Services.AddSingleton(new EmergencyPushOptions());
        builder.Services.AddSingleton<IEmergencyAlertRepository, EmergencyAlertRepository>();
        builder.Services.AddSingleton<IEmergencySettingsStore, EmergencySettingsStore>();
        builder.Services.AddSingleton<IEmergencyPushClient>(services => new HttpEmergencyPushClient(
            new HttpClient(),
            services.GetRequiredService<EmergencyPushOptions>(),
            services.GetRequiredService<ILogger<HttpEmergencyPushClient>>()));
#if ANDROID
        builder.Services.AddSingleton<IEmergencyLocationProvider, Platforms.Android.Services.Emergency.AndroidEmergencyLocationProvider>();
        builder.Services.AddSingleton<IEmergencyDialer, Platforms.Android.Services.Emergency.AndroidEmergencyDialer>();
        builder.Services.AddSingleton<IEmergencySmsSender, Platforms.Android.Services.Emergency.AndroidEmergencySmsSender>();
#else
        builder.Services.AddSingleton<IEmergencySmsSender, UnsupportedEmergencySmsSender>();
        builder.Services.AddSingleton(PhoneDialer.Default);
        builder.Services.AddSingleton<IEmergencyLocationProvider, MauiEmergencyLocationProvider>();
        builder.Services.AddSingleton<IEmergencyDialer, MauiEmergencyDialer>();
#endif
#if ANDROID
        builder.Services.AddSingleton<Platforms.Android.Services.Phone.AndroidDefaultDialerService>();
        builder.Services.AddSingleton<IDefaultDialerService>(services => services.GetRequiredService<Platforms.Android.Services.Phone.AndroidDefaultDialerService>());
        builder.Services.AddSingleton<IInAppCallPlacer, Platforms.Android.Services.Phone.AndroidInAppCallPlacer>();
        builder.Services.AddSingleton<IPhoneNumberFormatter, Platforms.Android.Services.Phone.AndroidPhoneNumberFormatter>();
        builder.Services.AddSingleton<Platforms.Android.Services.Phone.AndroidInCallPresenter>();
        builder.Services.AddSingleton<IInCallNavigator>(services => services.GetRequiredService<Platforms.Android.Services.Phone.AndroidInCallPresenter>());
#else
        builder.Services.AddSingleton<IDefaultDialerService, UnsupportedDefaultDialerService>();
        builder.Services.AddSingleton<IInAppCallPlacer, UnsupportedInAppCallPlacer>();
        builder.Services.AddSingleton<IPhoneNumberFormatter, PlainPhoneNumberFormatter>();
        builder.Services.AddSingleton<IInCallNavigator, UnsupportedInCallNavigator>();
#endif
        builder.Services.AddSingleton<IOngoingCallService, OngoingCallService>();

        // Calls stay in the own call screen while Erinnerfant is the default phone app (issue #97).
        builder.Services.AddSingleton<IPhoneCallLauncher>(services => new TrackingPhoneCallLauncher(
            new InAppPreferringCallLauncher(
                services.GetRequiredService<IDefaultDialerService>(),
                services.GetRequiredService<IInAppCallPlacer>(),
                services.GetRequiredService<IEmergencyDialer>(),
                services.GetRequiredService<ILogger<InAppPreferringCallLauncher>>()),
            services.GetRequiredService<ICallTracker>(),
            services.GetRequiredService<ILogger<TrackingPhoneCallLauncher>>()));
#if ANDROID
        builder.Services.AddSingleton<IDeviceDialerLauncher, Platforms.Android.Services.Calls.AndroidDeviceDialerLauncher>();
#else
        builder.Services.AddSingleton<IDeviceDialerLauncher, UnsupportedDeviceDialerLauncher>();
#endif
        builder.Services.AddSingleton<IEmergencyAlertDispatcher, EmergencyAlertDispatcher>();
        builder.Services.AddSingleton<IEmergencyHelpService, EmergencyHelpService>();
        builder.Services.AddSingleton<IAppSettingsLauncher, MauiAppSettingsLauncher>();

        // The shared read-only data pool of the diary and future quizzes; new sources are added here only.
        builder.Services.AddSingleton<IDataPoolSource, EventDataPoolSource>();
        builder.Services.AddSingleton<IDataPoolSource, AppointmentDataPoolSource>();
        builder.Services.AddSingleton<IDataPoolSource, PlaceDataPoolSource>();
        builder.Services.AddSingleton<IDataPoolSource, CallDataPoolSource>();
        builder.Services.AddSingleton<IDataPoolService, DataPoolService>();
        builder.Services.AddSingleton<IScoringExclusionRepository, ScoringExclusionRepository>();
        builder.Services.AddSingleton<IScoringExclusionService, ScoringExclusionService>();
        builder.Services.AddSingleton<IDiarySummaryBuilder, DiarySummaryBuilder>();

        // Central card system (#24): producers such as the periodic worker (#22) only publish card data.
        builder.Services.AddSingleton<ICardRepository, CardRepository>();
#if ANDROID
        builder.Services.AddSingleton<ICardAlertService, Platforms.Android.Services.Cards.AndroidCardAlertService>();
#else
        builder.Services.AddSingleton<ICardAlertService, UnsupportedCardAlertService>();
#endif
        builder.Services.AddSingleton<IGentleCueService, GentleCueService>();
        builder.Services.AddSingleton<ICardAlertCoordinator, CardAlertCoordinator>();
        builder.Services.AddSingleton<ICardService, CardService>();
        builder.Services.AddSingleton<IPendingCardLaunchCoordinator, PendingCardLaunchCoordinator>();
        builder.Services.AddSingleton<ICardLaunchService, CardLaunchService>();

        // Demo mode (#33): one switch accelerating the elephant, its visitors and the start page hints.
        builder.Services.AddSingleton<IDemoModeService, DemoModeService>();
        builder.Services.AddSingleton<IDemoHintCycler, DemoHintCycler>();

        // Demo area (#73): demo notifications through the real pipeline and a temporary, in-memory elephant mood.
        builder.Services.AddSingleton<IDemoMoodOverride, DemoMoodOverride>();
#if ANDROID
        builder.Services.AddSingleton<IDemoNotificationScheduler, Platforms.Android.Services.Demo.AndroidDemoNotificationScheduler>();
#endif
        builder.Services.AddSingleton<IDemoNotificationService, DemoNotificationService>();

        // Periodic worker for proactive hints (#22): producers in priority order, delivered only through the card system.
        builder.Services.AddSingleton(new ProactiveWorkerOptions());
        builder.Services.AddSingleton<IRandomProvider, SystemRandomProvider>();
        builder.Services.AddSingleton<IProactiveDeliveryRepository, ProactiveDeliveryRepository>();
        builder.Services.AddSingleton<IProactiveCardProducer, ContactReminderCardProducer>();
        builder.Services.AddSingleton(new ProactiveEngagementOptions());
        builder.Services.AddSingleton<IEngagementStateStore, PreferencesEngagementStateStore>();
        builder.Services.AddSingleton<IProactiveEngagementService, ProactiveEngagementService>();
        builder.Services.AddSingleton<IProactiveCardProducer, CheckInCardProducer>();
        builder.Services.AddSingleton<IMorningRoutineStateStore, PreferencesMorningRoutineStateStore>();
        builder.Services.AddSingleton<IProactiveCardProducer, MorningRoutineCardProducer>();
        builder.Services.AddSingleton<IMoodHintStateStore, PreferencesMoodHintStateStore>();
        builder.Services.AddSingleton<IProactiveCardProducer, MoodHintCardProducer>();
        builder.Services.AddSingleton<IProactiveWorkerService, ProactiveWorkerService>();
#if ANDROID
        builder.Services.AddSingleton<IProactiveWorkerScheduler, Platforms.Android.Services.Proactive.AndroidProactiveWorkerScheduler>();
#else
        builder.Services.AddSingleton<IProactiveWorkerScheduler, UnsupportedProactiveWorkerScheduler>();
#endif

        // Games (#26, #27): data pool -> quiz engine -> scoring engine -> adaptive engine, guests never stored.
        builder.Services.AddSingleton<IScoreRepository, ScoreRepository>();
        builder.Services.AddSingleton(new TamagotchiOptions());
        builder.Services.AddSingleton<ITamagotchiService, TamagotchiService>();
        builder.Services.AddSingleton<IAdminMetricsService, AdminMetricsService>();
        builder.Services.AddSingleton<IQuizHighScoreRepository, QuizHighScoreRepository>();
        builder.Services.AddSingleton<IGameSessionRepository, GameSessionRepository>();
        builder.Services.AddSingleton<IQuizControlRepository, QuizControlRepository>();
        builder.Services.AddSingleton<IProfileAnswerRepository, ProfileAnswerRepository>();
        builder.Services.AddSingleton<IDiceQuizRoundRepository, DiceQuizRoundRepository>();
        builder.Services.AddSingleton<IDrawingRoundRepository, DrawingRoundRepository>();
        builder.Services.AddSingleton<IPlayerService, PlayerService>();
        builder.Services.AddSingleton<IPlayerAgeProvider, PlayerAgeProvider>();
        builder.Services.AddSingleton<ISetupReonboardingStore, PreferencesSetupReonboardingStore>();
        builder.Services.AddSingleton<ISetupRequirementService, SetupRequirementService>();
        builder.Services.AddSingleton<IScoringEngine, ScoringEngine>();
        builder.Services.AddSingleton<IUnknownMatchAiFallback, NoOpUnknownMatchAiFallback>();
        builder.Services.AddSingleton<IMatchingService, MatchingService>();
        builder.Services.AddSingleton<IAdaptiveEngine, AdaptiveEngine>();
        builder.Services.AddSingleton<IImageSizeReader, MauiImageSizeReader>();
        builder.Services.AddSingleton(new PhotoStorageOptions(Path.Combine(FileSystem.AppDataDirectory, PhotoStorageOptions.DefaultFolderName)));
        builder.Services.AddSingleton(new ShortcutIconStorageOptions(Path.Combine(FileSystem.AppDataDirectory, ShortcutIconStorageOptions.DefaultFolderName)));
        builder.Services.AddSingleton<IShortcutIconService>(sp => new ShortcutIconService(
            sp.GetRequiredService<ShortcutIconStorageOptions>(),
            new HttpClient { Timeout = TimeSpan.FromSeconds(10) },
            sp.GetRequiredService<ILogger<ShortcutIconService>>()));
        builder.Services.AddSingleton<IPickedPhotoStore, FilePickedPhotoStore>();
        builder.Services.AddSingleton<IPhotoPicker, MauiPhotoPicker>();
        builder.Services.AddSingleton<ISharedPhotoImportService, SharedPhotoImportService>();
#if ANDROID
        builder.Services.AddSingleton<Platforms.Android.Services.Photos.AndroidSharedPhotoReader>();
#endif
        builder.Services.AddSingleton<SharedPhotoCoordinator>();
        builder.Services.AddSingleton(new ThumbnailOptions(Path.Combine(FileSystem.CacheDirectory, ThumbnailOptions.DefaultFolderName)));
        builder.Services.AddSingleton<IPhotoThumbnailRepository, PhotoThumbnailRepository>();
#if ANDROID
        builder.Services.AddSingleton<IThumbnailGenerator, Platforms.Android.Services.Photos.AndroidThumbnailGenerator>();
#else
        builder.Services.AddSingleton<IThumbnailGenerator, UnsupportedThumbnailGenerator>();
#endif
        builder.Services.AddSingleton<IPhotoThumbnailService, PhotoThumbnailService>();
        builder.Services.AddSingleton<IDiaryPhotoReader, DiaryPhotoReader>();
        builder.Services.AddSingleton(new GalleryStorageOptions(Path.Combine(FileSystem.AppDataDirectory, GalleryStorageOptions.DefaultFolderName)));
        builder.Services.AddSingleton<IPhotoGalleryRepository, PhotoGalleryRepository>();
        builder.Services.AddSingleton<IGalleryPhotoTagRepository, GalleryPhotoTagRepository>();
        builder.Services.AddSingleton<IPhotoViewRepository, PhotoViewRepository>();
        builder.Services.AddSingleton<IPhotoViewTracker, PhotoViewTracker>();
        builder.Services.AddSingleton<IPhotoGalleryService, PhotoGalleryService>();
        builder.Services.AddSingleton<IUserPhotoPoolService, UserPhotoPoolService>();
        builder.Services.AddSingleton<IPuzzlePhotoCandidateProvider, UserPhotoPoolPuzzleProvider>();
        builder.Services.AddSingleton<IPuzzlePhotoSource, PuzzlePhotoSource>();
        builder.Services.AddSingleton<IImagePuzzleEngine, ImagePuzzleEngine>();
        builder.Services.AddSingleton<IFindHugoEngine, FindHugoEngine>();
        builder.Services.AddSingleton<IDiceQuizEngine, DiceQuizEngine>();
        builder.Services.AddSingleton<IStroopEngine, StroopEngine>();
        builder.Services.AddSingleton<ISimonSaysEngine, SimonSaysEngine>();
        builder.Services.AddSingleton<IReactionTestEngine, ReactionTestEngine>();
        builder.Services.AddSingleton<IDrawingGameEngine, DrawingGameEngine>();
        builder.Services.AddSingleton<IQuestionCatalogAssetReader, MauiQuestionCatalogAssetReader>();
        builder.Services.AddSingleton<IQuestionCatalogService, QuestionCatalogService>();
        builder.Services.AddSingleton<IQuizQuestionSource, CatalogQuestionSource>();
        builder.Services.AddSingleton<IKnowledgeRepository, KnowledgeRepository>();
        builder.Services.AddSingleton<IKnowledgeStateStore, PreferencesKnowledgeStateStore>();
        builder.Services.AddSingleton<IKnowledgeWriter, KnowledgeWriter>();
        builder.Services.AddSingleton<IKnowledgeCleanupService, KnowledgeCleanupService>();
        builder.Services.AddSingleton<IKnowledgeBackfillService, KnowledgeBackfillService>();
        builder.Services.AddSingleton<IQuizQuestionSource, DiaryQuestionSource>();
        builder.Services.AddSingleton<IQuizQuestionSource, KnowledgeQuestionSource>();
        builder.Services.AddSingleton<IQuizQuestionSource, PictureRiddleQuestionSource>();
        builder.Services.AddSingleton<IQuizQuestionSourceResolver, QuizQuestionSourceResolver>();
        builder.Services.AddSingleton<IMorningRoutineService, MorningRoutineService>();
#if ANDROID
        builder.Services.AddSingleton<Erinnerfant.Services.Power.IBatteryOptimizationService, Platforms.Android.Services.Power.AndroidBatteryOptimizationService>();
#else
        builder.Services.AddSingleton<Erinnerfant.Services.Power.IBatteryOptimizationService, Erinnerfant.Services.Power.UnsupportedBatteryOptimizationService>();
#endif
#if ANDROID
        builder.Services.AddSingleton<Erinnerfant.Services.PermissionOverview.IPermissionPlatform, Platforms.Android.Services.PermissionOverview.AndroidPermissionPlatform>();
#else
        builder.Services.AddSingleton<Erinnerfant.Services.PermissionOverview.IPermissionPlatform, Erinnerfant.Services.PermissionOverview.UnsupportedPermissionPlatform>();
#endif
        builder.Services.AddSingleton<Erinnerfant.Services.PermissionOverview.IPermissionsOverviewService, Erinnerfant.Services.PermissionOverview.PermissionsOverviewService>();
#if ANDROID
        builder.Services.AddSingleton<IAudioClipPlayer, Platforms.Android.Services.Quiz.AndroidAudioClipPlayer>();
#else
        builder.Services.AddSingleton<IAudioClipPlayer, UnsupportedAudioClipPlayer>();
#endif
        builder.Services.AddSingleton<IGameImageStore, MauiGameImageStore>();
        builder.Services.AddSingleton<IQuizInvitationService, QuizInvitationService>();
        builder.Services.AddSingleton(TextToSpeech.Default);
        builder.Services.AddSingleton<ITextToSpeechService, MauiTextToSpeechService>();

        builder.Services.AddSingleton<INavigationHistory, NavigationHistory>();
        builder.Services.AddSingleton<INavigationService, ShellNavigationService>();
        builder.Services.AddSingleton<IBackNavigationCoordinator, BackNavigationCoordinator>();
        builder.Services.AddSingleton<INavigationStackHost, ShellNavigationStackHost>();
        builder.Services.AddSingleton<IHomeNavigationService, HomeNavigationService>();
        builder.Services.AddSingleton<IDialogService, ShellDialogService>();
        builder.Services.AddSingleton<IUiDispatcher, MainThreadUiDispatcher>();
        builder.Services.AddSingleton(TimeProvider.System);
#if ANDROID
        builder.Services.AddSingleton<Platforms.Android.Services.Clock.AndroidSystemClockMonitor>();
        builder.Services.AddSingleton<ISystemClockMonitor>(services => services.GetRequiredService<Platforms.Android.Services.Clock.AndroidSystemClockMonitor>());
#else
        builder.Services.AddSingleton<ISystemClockMonitor, UnsupportedSystemClockMonitor>();
#endif

        // Alarms of the own clock page (#106).
        builder.Services.AddSingleton<IAlarmRepository, AlarmRepository>();
#if ANDROID
        builder.Services.AddSingleton<IAlarmScheduler, Platforms.Android.Services.Clock.AndroidAlarmScheduler>();
        builder.Services.AddSingleton<IAlarmPermissionService, Platforms.Android.Services.Clock.AndroidAlarmPermissionService>();
#else
        builder.Services.AddSingleton<IAlarmScheduler, UnsupportedAlarmScheduler>();
        builder.Services.AddSingleton<IAlarmPermissionService, UnsupportedAlarmPermissionService>();
#endif
        builder.Services.AddSingleton<IAlarmService, AlarmService>();
        builder.Services.AddSingleton(Preferences.Default);
        builder.Services.AddSingleton<ISettingsService, PreferencesSettingsService>();
        builder.Services.AddSingleton<ICapabilityProfileMapper, CapabilityProfileMapper>();
        builder.Services.AddSingleton<ICapabilityProfileStore, PreferencesCapabilityProfileStore>();
        builder.Services.AddSingleton<Erinnerfant.Services.Quiz.IGameExitPlacementPolicy, Erinnerfant.Services.Quiz.GameExitPlacementPolicy>();
        builder.Services.AddSingleton<IDashboardWidgetSettingsService, PreferencesDashboardWidgetSettingsService>();
        builder.Services.AddSingleton<IDashboardSectionOrderService, PreferencesDashboardSectionOrderService>();
        builder.Services.AddSingleton<IBottomNavigationService, PreferencesBottomNavigationService>();
        builder.Services.AddSingleton<IQuickLaunchAppSettingsService, PreferencesQuickLaunchAppSettingsService>();
        builder.Services.AddSingleton<INewsSettingsService, PreferencesNewsSettingsService>();
        builder.Services.AddSingleton<INewsService>(services => new RssNewsService(
            new HttpClient { Timeout = TimeSpan.FromSeconds(15) },
            services.GetRequiredService<INewsSettingsService>(),
            services.GetRequiredService<ILogger<RssNewsService>>()));
        builder.Services.AddSingleton<IAppUsageHistoryService, PreferencesAppUsageHistoryService>();
#if ANDROID
        builder.Services.AddSingleton<IActiveNotificationSource, Platforms.Android.Services.Apps.AndroidActiveNotificationSource>();
#else
        builder.Services.AddSingleton<IActiveNotificationSource, UnsupportedActiveNotificationSource>();
#endif
        builder.Services.AddSingleton<IAppNotificationBadgeService, AppNotificationBadgeService>();
#if ANDROID
        builder.Services.AddSingleton<IDynamicColorProvider, Platforms.Android.Services.AndroidDynamicColorProvider>();
        builder.Services.AddSingleton<ISystemAccessibilityService, Platforms.Android.Services.AndroidSystemAccessibilityService>();
        builder.Services.AddSingleton<ISystemBarService, Platforms.Android.Services.AndroidSystemBarService>();
#else
        builder.Services.AddSingleton<IDynamicColorProvider, UnsupportedDynamicColorProvider>();
        builder.Services.AddSingleton<ISystemAccessibilityService, DefaultSystemAccessibilityService>();
        builder.Services.AddSingleton<ISystemBarService, ToolkitSystemBarService>();
#endif

        // Resolved by the App constructor: it and its dependencies must not create pages or controls (see issue #16).
        builder.Services.AddSingleton<IThemeService, ThemeService>();

        // Landscape of the elephant shared with the task colors (issue #87); started by the pages that show them.
        builder.Services.AddSingleton<IElephantSceneState, Erinnerfant.Services.Gamification.ElephantSceneState>();
        builder.Services.AddSingleton<Erinnerfant.Services.Theming.Maui.SceneGroundResourceService>();
        builder.Services.AddSingleton(SpeechToText.Default);
        builder.Services.AddSingleton<ISpeechToTextService, ToolkitSpeechToTextService>();
        builder.Services.AddSingleton<IListService, ListService>();
        builder.Services.AddSingleton(SecureStorage.Default);
        builder.Services.AddSingleton<ISecureKeyValueStore, SecureStorageKeyValueStore>();
        builder.Services.AddSingleton<IPinHasher, Pbkdf2PinHasher>();
#if ANDROID
        builder.Services.AddSingleton<IBiometricAuthService, Platforms.Android.Services.AndroidBiometricAuthService>();
#elif IOS
        builder.Services.AddSingleton<IBiometricAuthService, Platforms.iOS.Services.AppleBiometricAuthService>();
#else
        builder.Services.AddSingleton<IBiometricAuthService, UnsupportedBiometricAuthService>();
#endif
        builder.Services.AddSingleton<ISecurityService, SecurityService>();
        builder.Services.AddSingleton<IUserActivityMonitor, UserActivityMonitor>();
        builder.Services.AddSingleton<IAdminSessionService, AdminSessionService>();
        builder.Services.AddSingleton<Erinnerfant.Services.Security.IExternalSystemUiGuard, Erinnerfant.Services.Security.ExternalSystemUiGuard>();
        builder.Services.AddSingleton<HorizontalSwipeService>();
        builder.Services.AddSingleton<IDrawerDragInput, DrawerDragController>();
        builder.Services.AddSingleton<IHorizontalSwipeSource>(services => services.GetRequiredService<HorizontalSwipeService>());
        builder.Services.AddSingleton<IHorizontalSwipeInput>(services => services.GetRequiredService<HorizontalSwipeService>());
        builder.Services.AddSingleton<IUserLockService, UserLockService>();
        builder.Services.AddSingleton(Connectivity.Current);
        builder.Services.AddSingleton<IConnectivityChecker, MauiConnectivityChecker>();

        // AI requests only ever go to our own backend; no backend is configured yet, so AI reports Unavailable.
        builder.Services.AddSingleton(new AiBackendOptions());
        builder.Services.AddSingleton<IAiBackendClient>(services => new HttpAiBackendClient(
            new HttpClient(),
            services.GetRequiredService<AiBackendOptions>(),
            services.GetRequiredService<ILogger<HttpAiBackendClient>>()));
        builder.Services.AddSingleton<IAiService, NoOpAiService>();

        // ViewModels
        builder.Services.AddTransient<VoiceInputViewModel>();
        builder.Services.AddTransient<MainViewModel>();
        builder.Services.AddSingleton<WidgetActionMenuViewModel>();
        builder.Services.AddTransient<DashboardHeaderViewModel>();
        builder.Services.AddTransient<DashboardAppearanceViewModel>();
        builder.Services.AddTransient<DashboardTaskBarViewModel>();
        builder.Services.AddTransient<DashboardMissedCallsViewModel>();
        builder.Services.AddSingleton<OngoingCallBannerViewModel>();
        builder.Services.AddTransient<TasksViewModel>();
        builder.Services.AddHomeWidgets();
        builder.Services.AddTransient<DashboardSectionLayoutViewModel>();
        builder.Services.AddTransient<DashboardSectionOrderEditorViewModel>();
        builder.Services.AddTransient<BottomNavigationEditorViewModel>();
        builder.Services.AddTransient<DashboardContactsViewModel>();
        builder.Services.AddTransient<DashboardPlacesViewModel>();
        builder.Services.AddTransient<DashboardListsViewModel>();
        builder.Services.AddTransient<DashboardAppointmentsViewModel>();
        builder.Services.AddTransient<DashboardGalleryWidgetViewModel>();
        builder.Services.AddTransient<DashboardAppsViewModel>();
        builder.Services.AddTransient<DashboardTamagotchiViewModel>();
        builder.Services.AddTransient<DashboardEngagementViewModel>();
        builder.Services.AddTransient<DiaryTimelineViewModel>();
        builder.Services.AddTransient<DiaryCallAccessViewModel>();
        builder.Services.AddTransient<CardFeedViewModel>();
        builder.Services.AddTransient<DiaryViewModel>();
        builder.Services.AddTransient<DashboardTodayCardViewModel>();
        builder.Services.AddTransient<EmergencyHelpViewModel>();
        builder.Services.AddTransient<LogEventViewModel>();
        builder.Services.AddTransient<AppointmentViewModel>();
        builder.Services.AddTransient<SetupViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();
        builder.Services.AddTransient<SettingsGroupViewModel>();
        builder.Services.AddTransient<AppearanceSettingsViewModel>();
        builder.Services.AddTransient<DashboardWidgetSettingsViewModel>();
        builder.Services.AddTransient<KioskSettingsViewModel>();
        builder.Services.AddTransient<PermissionsSettingsViewModel>();
        builder.Services.AddTransient<InCallViewModel>();
        builder.Services.AddTransient<DialpadViewModel>();
        builder.Services.AddTransient<PhoneViewModel>();
        builder.Services.AddTransient<PhoneContactEditViewModel>();
        builder.Services.AddTransient<ContactBookViewModel>();
        builder.Services.AddTransient<QuickLaunchSettingsViewModel>();
        builder.Services.AddTransient<NewsSettingsViewModel>();
        builder.Services.AddTransient<NewsViewModel>();
        builder.Services.AddTransient<NewsArticleViewModel>();
        builder.Services.AddTransient<DocumentViewerViewModel>();
        builder.Services.AddTransient<PhotoSettingsViewModel>();
        builder.Services.AddTransient<GalleryManagementViewModel>();
        builder.Services.AddTransient<GalleryEditViewModel>();
        builder.Services.AddTransient<GalleriesViewModel>();
        builder.Services.AddTransient<GalleryViewerViewModel>();
        builder.Services.AddTransient<AdminDashboardViewModel>();
        builder.Services.AddTransient<AdminProfileViewModel>();
        builder.Services.AddTransient<ListsViewModel>();
        builder.Services.AddTransient<CreateListViewModel>();
        builder.Services.AddTransient<ListDetailViewModel>();
        builder.Services.AddTransient<ClockViewModel>();
        builder.Services.AddTransient<AlarmEditViewModel>();
        builder.Services.AddTransient<PinEntryViewModel>();
        builder.Services.AddTransient<SecuritySettingsViewModel>();
        builder.Services.AddTransient<PersonEditViewModel>();
        builder.Services.AddTransient<EmergencySettingsViewModel>();
        builder.Services.AddTransient<FeatureSettingsViewModel>();
        builder.Services.AddTransient<CallNoteViewModel>();
        builder.Services.AddTransient<PlacesViewModel>();
        builder.Services.AddTransient<PlaceEditViewModel>();
        builder.Services.AddSingleton<IPlaceOverviewService, PlaceOverviewService>();
        builder.Services.AddTransient<PlacesOverviewViewModel>();
        builder.Services.AddTransient<PlacesOverviewPage>();
        builder.Services.AddTransient<VehicleEditViewModel>();
        builder.Services.AddTransient<ContactsViewModel>();
        builder.Services.AddTransient<ContactEditViewModel>();
        builder.Services.AddTransient<ProactiveSettingsViewModel>();
        builder.Services.AddTransient<DemoSettingsViewModel>();
        builder.Services.AddTransient<ScoringRecordsViewModel>();
        builder.Services.AddTransient<OpenGameCardViewModel>();
        builder.Services.AddTransient<GamesViewModel>();
        builder.Services.AddTransient<ImagePuzzleViewModel>();
        builder.Services.AddTransient<FindHugoViewModel>();
        builder.Services.AddTransient<DiceQuizViewModel>();
        builder.Services.AddTransient<StroopViewModel>();
        builder.Services.AddTransient<SimonSaysViewModel>();
        builder.Services.AddTransient<ReactionTestViewModel>();
        builder.Services.AddTransient<DrawingViewModel>();
        builder.Services.AddTransient<MorningRoutineViewModel>();
        builder.Services.AddTransient<RecallQuizViewModel>();
        builder.Services.AddSingleton<TrackingIndicatorViewModel>();
        builder.Services.AddSingleton<FlyoutViewModel>();

        // Shell and pages
        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddSingleton<AppAccessCoordinator>();
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<DiaryPage>();
        builder.Services.AddTransient<TasksPage>();
        builder.Services.AddTransient<LogEventPage>();
        builder.Services.AddTransient<AppointmentPage>();
        builder.Services.AddTransient<SetupPage>();
        builder.Services.AddTransient<SettingsPage>();
        builder.Services.AddTransient<SettingsGroupPage>();
        builder.Services.AddTransient<AppearanceSettingsPage>();
        builder.Services.AddTransient<DashboardWidgetSettingsPage>();
        builder.Services.AddTransient<KioskSettingsPage>();
        builder.Services.AddTransient<PermissionsSettingsPage>();
        builder.Services.AddTransient<QuickLaunchSettingsPage>();
        builder.Services.AddTransient<NewsSettingsPage>();
        builder.Services.AddTransient<NewsPage>();
        builder.Services.AddTransient<NewsArticlePage>();
        builder.Services.AddTransient<DocumentViewerPage>();
        builder.Services.AddTransient<WebShortcutPage>();
        builder.Services.AddTransient<SaveWebShortcutPage>();
        builder.Services.AddTransient<PhotoSettingsPage>();
        builder.Services.AddTransient<GalleryManagementPage>();
        builder.Services.AddTransient<GalleryEditPage>();
        builder.Services.AddTransient<GalleriesPage>();
        builder.Services.AddTransient<GalleryViewerPage>();
        builder.Services.AddTransient<AdminDashboardPage>();
        builder.Services.AddTransient<AdminProfilePage>();
        builder.Services.AddTransient<ListsPage>();
        builder.Services.AddTransient<CreateListPage>();
        builder.Services.AddTransient<ListDetailPage>();
        builder.Services.AddTransient<ClockPage>();
        builder.Services.AddTransient<AlarmEditPage>();
        builder.Services.AddTransient<PinEntryPage>();
        builder.Services.AddTransient<SecuritySettingsPage>();
        builder.Services.AddTransient<PersonEditPage>();
        builder.Services.AddTransient<EmergencySettingsPage>();
        builder.Services.AddTransient<FeatureSettingsPage>();
        builder.Services.AddTransient<CallNotePage>();
        builder.Services.AddTransient<PlacesPage>();
        builder.Services.AddTransient<PlaceEditPage>();
        builder.Services.AddTransient<VehicleEditPage>();
        builder.Services.AddTransient<ContactsPage>();
        builder.Services.AddTransient<ContactEditPage>();
        builder.Services.AddTransient<PhonePage>();
        builder.Services.AddTransient<PhoneContactEditPage>();
        builder.Services.AddTransient<ContactBookPage>();
        builder.Services.AddTransient<ProactiveSettingsPage>();
        builder.Services.AddTransient<DemoSettingsPage>();
        builder.Services.AddTransient<ScoringRecordsPage>();
        builder.Services.AddTransient<GamesPage>();
        builder.Services.AddTransient<ImagePuzzlePage>();
        builder.Services.AddTransient<FindHugoPage>();
        builder.Services.AddTransient<DiceQuizPage>();
        builder.Services.AddTransient<StroopPage>();
        builder.Services.AddTransient<SimonSaysPage>();
        builder.Services.AddTransient<ReactionTestPage>();
        builder.Services.AddTransient<DrawingPage>();
        builder.Services.AddTransient<MorningRoutinePage>();
        builder.Services.AddTransient<RecallQuizPage>();

        var app = builder.Build();
        crashLog.Logger = app.Services.GetRequiredService<ILogger<CrashLog>>();
        crashLog.ReportPreviousCrash();
        return app;
    }
}
