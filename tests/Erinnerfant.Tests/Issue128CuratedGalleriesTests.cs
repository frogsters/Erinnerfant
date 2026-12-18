using System.Xml.Linq;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.Galleries;
using Erinnerfant.Models.Photos;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Galleries;
using Erinnerfant.Services.Photos;
using Erinnerfant.Services.Proactive;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Speech;
using Erinnerfant.Services.Threading;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Covers curated memory galleries, photo pool / ImagePuzzle integration, senior gallery viewer,
/// start page rotating photo widget and XAML guard rules (issue #128).
/// </summary>
public sealed class Issue128CuratedGalleriesTests : IAsyncDisposable
{
    private readonly string _tempDir;
    private readonly SqliteConnectionProvider _connectionProvider;
    private readonly PhotoGalleryRepository _repository;
    private readonly PhotoGalleryService _service;
    private readonly GalleryStorageOptions _storage;

    public Issue128CuratedGalleriesTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"erinnerfant-galleries-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        var dbPath = Path.Combine(_tempDir, "test.db");
        _storage = new GalleryStorageOptions(Path.Combine(_tempDir, "gallery-photos"));
        _connectionProvider = new SqliteConnectionProvider(
            new DatabaseOptions(dbPath),
            NullLogger<SqliteConnectionProvider>.Instance);
        _repository = new PhotoGalleryRepository(_connectionProvider);
        _service = new PhotoGalleryService(
            _repository,
            _storage,
            TimeProvider.System,
            NullLogger<PhotoGalleryService>.Instance);
    }

    public async ValueTask DisposeAsync()
    {
        await _connectionProvider.DisposeAsync();
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task Service_CrudReorderAndFileCleanup_WorkEndToEnd()
    {
        var family = await _service.CreateGalleryAsync("  Familie  ");
        var garden = await _service.CreateGalleryAsync("Unser Garten");

        Assert.Equal("Familie", family.Title);
        Assert.False(family.IsEnabledForGames);
        Assert.True(family.ShowInDashboardWidget);
        Assert.Equal(0, family.SortOrder);
        Assert.Equal(1, garden.SortOrder);

        var import = await _service.AddPhotosAsync(family.Id, [FakePhoto("oma.jpg"), FakePhoto("opa.png"), FakePhoto("notes.txt")]);
        Assert.Equal(2, import.Added.Count);
        Assert.Equal(1, import.Failed);
        Assert.All(import.Added, item => Assert.True(File.Exists(item.FilePath)));

        var firstPhoto = import.Added[0];
        var secondPhoto = import.Added[1];

        await _service.UpdatePhotoCaptionAsync(firstPhoto.Photo.Id, "  Sommer 1984 in Tirol  ");
        await _service.SetCoverPhotoAsync(family.Id, secondPhoto.Photo.Id);
        await _service.MovePhotoAsync(family.Id, secondPhoto.Photo.Id, -1);

        var photos = await _service.GetPhotosAsync(family.Id);
        Assert.Equal([secondPhoto.Photo.Id, firstPhoto.Photo.Id], photos.Select(p => p.Photo.Id).ToArray());
        Assert.Equal("Sommer 1984 in Tirol", photos[1].Photo.Caption);

        await _service.MoveGalleryAsync(garden.Id, -1);
        var summaries = await _service.GetGalleriesAsync();
        Assert.Equal([garden.Id, family.Id], summaries.Select(s => s.Gallery.Id).ToArray());
        Assert.Equal(secondPhoto.FilePath, summaries[1].CoverFilePath);
        Assert.Equal(2, summaries[1].PhotoCount);

        // Deleting cover photo removes its file and promotes remaining photo as cover.
        await _service.DeletePhotoAsync(secondPhoto.Photo.Id);
        Assert.False(File.Exists(secondPhoto.FilePath));
        var updatedFamily = await _service.GetGalleryAsync(family.Id);
        Assert.Equal(firstPhoto.Photo.Id, updatedFamily!.CoverPhotoId);

        // Deleting the gallery cleans up all remaining photo files and DB rows.
        await _service.DeleteGalleryAsync(family.Id);
        Assert.False(File.Exists(firstPhoto.FilePath));
        Assert.Null(await _service.GetGalleryAsync(family.Id));
        Assert.Empty(await _service.GetPhotosAsync(family.Id));
    }

    [Fact]
    public async Task Service_FiltersByGameSharingAndWidgetFlags()
    {
        var gameOnly = await _service.CreateGalleryAsync("Reisen");
        gameOnly.IsEnabledForGames = true;
        gameOnly.ShowInDashboardWidget = false;
        await _service.UpdateGalleryAsync(gameOnly);
        var gameImport = await _service.AddPhotosAsync(gameOnly.Id, [FakePhoto("alpen.jpg")]);
        await _service.UpdatePhotoCaptionAsync(gameImport.Added[0].Photo.Id, "Blick vom Gipfel");

        var widgetOnly = await _service.CreateGalleryAsync("Privat");
        widgetOnly.IsEnabledForGames = false;
        widgetOnly.ShowInDashboardWidget = true;
        await _service.UpdateGalleryAsync(widgetOnly);
        var widgetImport = await _service.AddPhotosAsync(widgetOnly.Id, [FakePhoto("familie.jpg")]);

        var gamePhotos = await _service.GetGamePhotosAsync();
        var widgetPhotos = await _service.GetDashboardWidgetPhotosAsync();

        var onlyGame = Assert.Single(gamePhotos);
        Assert.Equal(gameImport.Added[0].Photo.Id, onlyGame.Photo.Id);
        Assert.Equal("Blick vom Gipfel", onlyGame.Photo.Caption);

        var onlyWidget = Assert.Single(widgetPhotos);
        Assert.Equal(widgetImport.Added[0].Photo.Id, onlyWidget.Photo.Id);
    }

    [Fact]
    public async Task UserPhotoPoolService_IncludesOnlyGameEnabledGalleryPhotosWithCaption_AndPropagatesToPuzzle()
    {
        var enabled = await _service.CreateGalleryAsync("Landschaften");
        enabled.IsEnabledForGames = true;
        await _service.UpdateGalleryAsync(enabled);
        var enabledImport = await _service.AddPhotosAsync(enabled.Id, [FakePhoto("see.jpg")]);
        await _service.UpdatePhotoCaptionAsync(enabledImport.Added[0].Photo.Id, "Am Wolfgangsee 1995");

        var disabled = await _service.CreateGalleryAsync("Biografie");
        disabled.IsEnabledForGames = false;
        await _service.UpdateGalleryAsync(disabled);
        await _service.AddPhotosAsync(disabled.Id, [FakePhoto("dokument.jpg")]);

        var pool = new UserPhotoPoolService(
            new FixedSettingsService(),
            new EmptyPickedPhotoStore(),
            new EmptyContactService(),
            new FixedSizeReader(1200, 900),
            NullLogger<UserPhotoPoolService>.Instance,
            _service);

        var own = await pool.GetOwnPhotosAsync(new OwnPhotoRequest(10, PhotoSize.MinimumPuzzleSide, FillWithPlaceholders: false));
        var photo = Assert.Single(own);
        Assert.Equal(enabledImport.Added[0].FilePath, photo.Source);
        Assert.Equal("Am Wolfgangsee 1995", photo.Caption);

        var provider = new UserPhotoPoolPuzzleProvider(pool);
        var candidates = await provider.GetCandidatesAsync();
        Assert.Equal(enabledImport.Added[0].FilePath, candidates[0].Source);
        Assert.Equal("Am Wolfgangsee 1995", candidates[0].Caption);

        // Session round-trip preserves the gallery photo caption.
        var level = ImagePuzzleLevelCatalog.Get(1);
        var board = ImagePuzzleBoard.CreateShuffled(level.GridSize, level.RotatesPieces, seed: 42);
        var round = new ImagePuzzleRound(level, 42, candidates[0], board);
        var session = round.ToSession(Guid.NewGuid(), PlayerKind.MainUser, TimeSpan.FromSeconds(12), DateTime.UtcNow, DateTime.UtcNow);
        var engine = new ImagePuzzleEngine(new SinglePuzzlePhotoSource(candidates[0]), new FixedRandomProvider(0.1));
        var restored = engine.Restore(session);
        Assert.Equal("Am Wolfgangsee 1995", restored.Photo.Caption);
    }

    [Fact]
    public async Task ImagePuzzleViewModel_ShowsCaptionWhenSolvedWithCaption_AndHidesWithoutCaption()
    {
        var withCaption = new PuzzlePhoto("gallery/see.jpg", PuzzlePhotoKind.DiaryPhoto, "Unser Urlaub am Meer");
        var vmWithCaption = CreatePuzzleViewModel(withCaption);
        await vmWithCaption.LoadCommand.ExecuteAsync(null);
        await vmWithCaption.PlayerPicker.ChooseMainUserCommand.ExecuteAsync(null);
        vmWithCaption.StartCommand.Execute(null);
        Assert.False(vmWithCaption.HasPhotoCaption);

        await SolveBoardAsync(vmWithCaption);
        Assert.True(vmWithCaption.IsFinished);
        Assert.True(vmWithCaption.HasPhotoCaption);
        Assert.Equal("Unser Urlaub am Meer", vmWithCaption.PhotoCaption);

        var withoutCaption = new PuzzlePhoto("gallery/plain.jpg", PuzzlePhotoKind.DiaryPhoto, null);
        var vmWithoutCaption = CreatePuzzleViewModel(withoutCaption);
        await vmWithoutCaption.LoadCommand.ExecuteAsync(null);
        await vmWithoutCaption.PlayerPicker.ChooseMainUserCommand.ExecuteAsync(null);
        vmWithoutCaption.StartCommand.Execute(null);
        await SolveBoardAsync(vmWithoutCaption);
        Assert.True(vmWithoutCaption.IsFinished);
        Assert.False(vmWithoutCaption.HasPhotoCaption);
        Assert.Null(vmWithoutCaption.PhotoCaption);
    }

    [Fact]
    public async Task DashboardGalleryWidgetViewModel_RotatesWithoutImmediateRepeat_HidesWhenEmpty_AndOpensPhotoOnTap()
    {
        var widgetSettings = new InMemoryDashboardWidgetSettingsService(new DashboardWidgetSettings { ShowGalleryWidget = true });
        var nav = new RecordingNavigationService();
        var timerProvider = new ControllableTimeProvider();
        var vm = new DashboardGalleryWidgetViewModel(
            _service,
            widgetSettings,
            nav,
            new ImmediateUiDispatcher(),
            timerProvider,
            new FixedRandomProvider(0.0),
            NullLogger<DashboardGalleryWidgetViewModel>.Instance);

        // Empty state: widget stays cleanly hidden.
        await vm.LoadCommand.ExecuteAsync(null);
        Assert.False(vm.IsAvailable);
        Assert.Null(vm.CurrentPhotoPath);

        // Add two widget-enabled photos.
        var gallery = await _service.CreateGalleryAsync("Erinnerungen");
        var import = await _service.AddPhotosAsync(gallery.Id, [FakePhoto("eins.jpg"), FakePhoto("zwei.jpg")]);
        await _service.UpdatePhotoCaptionAsync(import.Added[0].Photo.Id, "Erstes Foto");
        await _service.UpdatePhotoCaptionAsync(import.Added[1].Photo.Id, "Zweites Foto");

        await vm.LoadCommand.ExecuteAsync(null);
        Assert.True(vm.IsAvailable);
        var firstId = vm.CurrentPhotoId;
        Assert.NotNull(firstId);

        // Activate starts timer; firing timer rotates to a different photo (never immediate repeat).
        vm.Activate();
        timerProvider.FireAll();
        var secondId = vm.CurrentPhotoId;
        Assert.NotEqual(firstId, secondId);

        // Tapping opens GalleryViewerPage directly at that exact photo.
        await vm.OpenCurrentPhotoCommand.ExecuteAsync(null);
        Assert.Equal(Routes.GalleryViewer, nav.LastRoute);
        Assert.True(GalleryNavigation.TryReadGuid(nav.LastParameters!, GalleryNavigation.GalleryIdParameter, out var navGalleryId));
        Assert.True(GalleryNavigation.TryReadGuid(nav.LastParameters!, GalleryNavigation.PhotoIdParameter, out var navPhotoId));
        Assert.Equal(gallery.Id, navGalleryId);
        Assert.Equal(secondId, navPhotoId);

        // Deactivate disposes timer so subsequent ticks do not rotate.
        vm.Deactivate();
        timerProvider.FireAll();
        Assert.Equal(secondId, vm.CurrentPhotoId);

        // Switching off the dashboard widget setting hides it immediately on reload.
        widgetSettings.Save(new DashboardWidgetSettings { ShowGalleryWidget = false });
        await vm.LoadCommand.ExecuteAsync(null);
        Assert.False(vm.IsAvailable);
    }

    [Fact]
    public async Task GalleryViewerViewModel_PagesManually_HidesEmptyCaptions_AndNeverAutoReads()
    {
        var gallery = await _service.CreateGalleryAsync("Ausflüge");
        var import = await _service.AddPhotosAsync(gallery.Id, [FakePhoto("a.jpg"), FakePhoto("b.jpg"), FakePhoto("c.jpg")]);
        await _service.UpdatePhotoCaptionAsync(import.Added[0].Photo.Id, "Im Schlosspark");
        await _service.UpdatePhotoCaptionAsync(import.Added[1].Photo.Id, string.Empty);
        await _service.UpdatePhotoCaptionAsync(import.Added[2].Photo.Id, "Kaffee auf der Terrasse");

        var speech = new RecordingSpeechService();
        var vm = new GalleryViewerViewModel(_service, speech, NullLogger<GalleryViewerViewModel>.Instance);
        vm.Initialize(gallery.Id, import.Added[1].Photo.Id);

        await vm.LoadCommand.ExecuteAsync(null);
        Assert.Equal("Ausflüge", vm.GalleryTitle);
        Assert.Equal(1, vm.CurrentIndex);
        Assert.Equal("2 von 3", vm.CounterText);
        Assert.False(vm.HasCaption);
        Assert.Empty(speech.SpokenTexts); // Never auto-reads!

        vm.PreviousCommand.Execute(null);
        Assert.Equal(0, vm.CurrentIndex);
        Assert.Equal("1 von 3", vm.CounterText);
        Assert.True(vm.HasCaption);
        Assert.Equal("Im Schlosspark", vm.Caption);
        Assert.False(vm.CanGoPrevious);
        Assert.True(vm.CanGoNext);

        await vm.ToggleReadAloudCommand.ExecuteAsync(null);
        Assert.Equal(["Im Schlosspark"], speech.SpokenTexts);

        vm.NextCommand.Execute(null);
        vm.NextCommand.Execute(null);
        Assert.Equal(2, vm.CurrentIndex);
        Assert.Equal("3 von 3", vm.CounterText);
        Assert.Equal("Kaffee auf der Terrasse", vm.Caption);
        Assert.False(vm.CanGoNext);
    }

    [Theory]
    [InlineData("Views/GalleriesPage.xaml")]
    [InlineData("Views/GalleryViewerPage.xaml")]
    [InlineData("Views/GalleryManagementPage.xaml")]
    [InlineData("Views/GalleryEditPage.xaml")]
    [InlineData("Views/PhotoSettingsPage.xaml")]
    [InlineData("Views/ImagePuzzlePage.xaml")]
    [InlineData("Views/MainPage.xaml")]
    public void GalleryPages_RespectXamlGuards(string relativePath)
    {
        var doc = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(relativePath));
        var descendants = doc.Descendants().ToList();

        Assert.DoesNotContain(descendants, e => e.Name.LocalName == "FlexLayout");
        foreach (var grid in descendants.Where(e => e.Name.LocalName == "Grid"))
        {
            foreach (var child in grid.Elements())
            {
                Assert.False(
                    child.Attribute("BindingContext") is not null && child.Attribute("IsVisible") is not null,
                    $"Grid child {child.Name.LocalName} in {relativePath} must not set both BindingContext and IsVisible.");
            }
        }
    }

    [Fact]
    public void Routes_ProtectAdminGalleryPagesAndKeepSeniorViewerOpen()
    {
        Assert.True(AdminRoutes.Contains(Routes.GalleryManagement));
        Assert.True(AdminRoutes.Contains(Routes.GalleryEdit));
        Assert.False(AdminRoutes.Contains(Routes.Galleries));
        Assert.False(AdminRoutes.Contains(Routes.GalleryViewer));
    }

    private static PickedPhotoFile FakePhoto(string fileName) =>
        new(fileName, _ => Task.FromResult<Stream>(new MemoryStream([0xFF, 0xD8, 0xFF, 0xD9])));

    private ImagePuzzleViewModel CreatePuzzleViewModel(PuzzlePhoto photo)
    {
        var random = new FixedRandomProvider(0.3);
        var scores = new ScoreRepository(_connectionProvider);
        var highScores = new QuizHighScoreRepository(_connectionProvider);
        var controls = new QuizControlRepository(_connectionProvider);
        var sessions = new GameSessionRepository(_connectionProvider);
        var people = new PersonRepository(_connectionProvider);
        var adaptive = new AdaptiveEngine(scores, controls, random, TimeProvider.System);
        var scoring = new ScoringEngine(scores, highScores, adaptive, TimeProvider.System, NullLogger<ScoringEngine>.Instance);
        var cards = new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), TimeProvider.System, NullLogger<CardService>.Instance);
        var engine = new SingleRoundPuzzleEngine(photo);
        return new ImagePuzzleViewModel(
            engine,
            adaptive,
            scoring,
            sessions,
            new PlayerService(people, NullLogger<PlayerService>.Instance),
            new FakeGameImageStore(),
            new RecordingSpeechService(),
            new FixedSettingsService(),
            new QuizInvitationService(cards, scores, new FakeFeatureFlagService(), TimeProvider.System),
            new RecordingNavigationService(),
            new StubDialogService(),
            new ImmediateUiDispatcher(),
            TimeProvider.System,
            NullLogger<ImagePuzzleViewModel>.Instance);
    }

    private static async Task SolveBoardAsync(ImagePuzzleViewModel vm)
    {
        // SingleRoundPuzzleEngine creates a 2x2 board with only slots 0 and 1 swapped, so one move solves it.
        await vm.MovePieceCommand.ExecuteAsync(new PuzzleMove(0, 1));
    }

    private sealed class SingleRoundPuzzleEngine(PuzzlePhoto photo) : IImagePuzzleEngine
    {
        public Task<ImagePuzzleRound> CreateRoundAsync(int level, CancellationToken cancellationToken = default)
        {
            var parameters = ImagePuzzleLevelCatalog.Get(1);
            // 2x2 board with slots 0 and 1 swapped: one swap solves it immediately.
            var board = ImagePuzzleBoard.Restore(3, false, "1|1:0,0:0,2:0,3:0,4:0,5:0,6:0,7:0,8:0", 0);
            return Task.FromResult(new ImagePuzzleRound(parameters, 1, photo, board));
        }

        public ImagePuzzleRound Restore(GameSession session) => throw new NotSupportedException();
    }

    private sealed class SinglePuzzlePhotoSource(PuzzlePhoto photo) : IPuzzlePhotoSource
    {
        public Task<PuzzlePhoto> PickAsync(CancellationToken cancellationToken = default) => Task.FromResult(photo);
    }

    private sealed class EmptyPickedPhotoStore : IPickedPhotoStore
    {
        public Task<IReadOnlyList<PhotoCandidate>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PhotoCandidate>>([]);

        public Task<PhotoImportResult> ImportAsync(IReadOnlyList<PickedPhotoFile> files, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PhotoImportResult(0, 0, 0));

        public Task ClearAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class EmptyContactService : IContactService
    {
        public Task<IReadOnlyList<SocialContact>> GetContactsAsync() => Task.FromResult<IReadOnlyList<SocialContact>>([]);
        public Task<IReadOnlyList<ContactPhoneNumber>> GetAllPhoneNumbersAsync() => Task.FromResult<IReadOnlyList<ContactPhoneNumber>>([]);
        public Task<SocialContactDetails?> GetContactAsync(Guid id) => Task.FromResult<SocialContactDetails?>(null);
        public Task<SocialContactDetails?> GetContactByDeviceIdAsync(string deviceContactId) => Task.FromResult<SocialContactDetails?>(null);
        public Task<SocialContact?> SaveFromAddressBookAsync(string deviceContactId, string displayName, IReadOnlyList<string> phoneNumbers, ContactGroup? group) => Task.FromResult<SocialContact?>(null);
        public Task SetGroupAsync(Guid id, ContactGroup? group) => Task.CompletedTask;
        public Task SetImportanceAsync(Guid id, ContactImportance importance) => Task.CompletedTask;
        public Task DeleteContactAsync(Guid id) => Task.CompletedTask;
    }

    private sealed class FixedSizeReader(int width, int height) : IImageSizeReader
    {
        public Task<PhotoSize?> ReadAsync(string source, CancellationToken cancellationToken = default) =>
            Task.FromResult<PhotoSize?>(new PhotoSize(width, height));
    }

    private sealed class FixedSettingsService : ISettingsService
    {
        public AppSettings Current { get; private set; } = new();
        public event EventHandler<AppSettings>? Changed;
        public void Save(AppSettings settings)
        {
            Current = settings;
            Changed?.Invoke(this, settings);
        }
    }

    private sealed class InMemoryDashboardWidgetSettingsService(DashboardWidgetSettings initial) : IDashboardWidgetSettingsService
    {
        public DashboardWidgetSettings Current { get; private set; } = initial;
        public event EventHandler<DashboardWidgetSettings>? Changed;
        public void Save(DashboardWidgetSettings settings)
        {
            Current = settings;
            Changed?.Invoke(this, settings);
        }
    }

    private sealed class RecordingNavigationService : INavigationService
    {
        public string? LastRoute { get; private set; }
        public IDictionary<string, object>? LastParameters { get; private set; }

        public Task GoToAsync(string route)
        {
            LastRoute = route;
            LastParameters = null;
            return Task.CompletedTask;
        }

        public Task PushAsync(string route, IDictionary<string, object>? parameters = null)
        {
            LastRoute = route;
            LastParameters = parameters;
            return Task.CompletedTask;
        }

        public Task ReplaceAsync(string route, IDictionary<string, object>? parameters = null)
        {
            LastRoute = route;
            LastParameters = parameters;
            return Task.CompletedTask;
        }

        public Task GoBackAsync() => Task.CompletedTask;
    }

    private sealed class StubDialogService : IDialogService
    {
        public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel) => Task.FromResult(true);
        public Task AlertAsync(string title, string message, string cancel) => Task.CompletedTask;
        public Task<string?> PromptAsync(string title, string message, string accept, string cancel, string? initialValue = null) => Task.FromResult<string?>(null);
        public Task<string?> ChooseAsync(string title, string cancel, IReadOnlyList<string> options) => Task.FromResult<string?>(null);
    }

    private sealed class ImmediateUiDispatcher : IUiDispatcher
    {
        public void Post(Action action) => action();
    }

    private sealed class FixedRandomProvider(double value) : IRandomProvider
    {
        public double NextDouble() => value;
    }

    private sealed class RecordingSpeechService : ITextToSpeechService
    {
        public List<string> SpokenTexts { get; } = [];

        public Task<bool> SpeakAsync(string text, CancellationToken cancellationToken = default)
        {
            SpokenTexts.Add(text);
            return Task.FromResult(true);
        }
    }

    private sealed class ControllableTimeProvider : TimeProvider
    {
        private readonly List<ControllableTimer> _timers = [];

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new ControllableTimer(callback, state, _timers);
            _timers.Add(timer);
            return timer;
        }

        public void FireAll()
        {
            foreach (var timer in _timers.ToList())
            {
                timer.Fire();
            }
        }

        private sealed class ControllableTimer(TimerCallback callback, object? state, List<ControllableTimer> owner) : ITimer
        {
            private bool _disposed;

            public void Fire()
            {
                if (!_disposed)
                {
                    callback(state);
                }
            }

            public bool Change(TimeSpan dueTime, TimeSpan period) => !_disposed;

            public void Dispose()
            {
                _disposed = true;
                owner.Remove(this);
            }

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }
}
