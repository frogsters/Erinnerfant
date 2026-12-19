using System.Xml.Linq;
using Erinnerfant.Data;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.HomeWidgets;
using Erinnerfant.Services.Security;
using Erinnerfant.ViewModels;
using Erinnerfant.ViewModels.HomeWidgets;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Unit and XAML-rule tests for sharing browser and in-app web links onto the start page (issue #161).
/// </summary>
public sealed class Issue161SharedBrowserLinkTests
{
    [Theory]
    [InlineData("https://wetter.orf.at", null, "https://wetter.orf.at/", "wetter.orf.at")]
    [InlineData("https://www.orf.at/stories/123/", null, "https://www.orf.at/stories/123/", "orf.at")]
    [InlineData("http://example.org", null, "http://example.org/", "example.org")]
    [InlineData("ORF Wetter - https://wetter.orf.at", null, "https://wetter.orf.at/", "ORF Wetter")]
    [InlineData("ORF Wetter\nhttps://wetter.orf.at/wien/", null, "https://wetter.orf.at/wien/", "ORF Wetter")]
    [InlineData("Schau mal: https://orf.at/stories/123.", null, "https://orf.at/stories/123", "Schau mal")]
    [InlineData("https://de.wikipedia.org/wiki/Wien_(Begriffsklaerung)", null, "https://de.wikipedia.org/wiki/Wien_(Begriffsklaerung)", "de.wikipedia.org")]
    [InlineData("ORF Wetter - https://wetter.orf.at", "Wetter in Wien", "https://wetter.orf.at/", "Wetter in Wien")]
    [InlineData("https://wetter.orf.at", "https://wetter.orf.at", "https://wetter.orf.at/", "wetter.orf.at")]
    public void SharedLinkParser_ExtractsValidHttpUrlsAndDerivesCleanTitle(
        string sharedText,
        string? subject,
        string expectedUrl,
        string expectedTitle)
    {
        var result = SharedLinkParser.Parse(sharedText, subject);

        Assert.True(result.IsValid);
        Assert.NotNull(result.Uri);
        Assert.Equal(expectedUrl, result.Uri!.AbsoluteUri);
        Assert.Equal(expectedTitle, result.SuggestedTitle);
        Assert.False(result.HasNonHttpScheme);
    }

    [Theory]
    [InlineData("javascript:alert(1)", true)]
    [InlineData("file:///etc/passwd", true)]
    [InlineData("content://media/external/images/123", true)]
    [InlineData("mailto:oma@example.org", true)]
    [InlineData("Nur ein normaler Text ohne Link", false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void SharedLinkParser_RejectsDisallowedSchemesAndPlainText(string sharedText, bool expectedNonHttpScheme)
    {
        var result = SharedLinkParser.Parse(sharedText, "Betreff");

        Assert.False(result.IsValid);
        Assert.Null(result.Uri);
        Assert.Equal(expectedNonHttpScheme, result.HasNonHttpScheme);
    }

    [Fact]
    public void SharedLinkParser_SuggestTitle_PrefersDocumentTitleAndFallsBackToHost()
    {
        var uri = new Uri("https://www.wetter.orf.at/wien/");

        Assert.Equal("Wien Wetter", SharedLinkParser.SuggestTitle("  Wien   Wetter  ", uri));
        Assert.Equal("wetter.orf.at", SharedLinkParser.SuggestTitle("", uri));
        Assert.Equal("wetter.orf.at", SharedLinkParser.SuggestTitle("https://www.wetter.orf.at/wien/", uri));
    }

    [Fact]
    public async Task HomeShortcutSaver_WhenZeroSectionsExist_AutoCreatesWidgetAtBottom()
    {
        var repo = new InMemoryWidgetRepo(
        [
            new HomeWidgetInstance { Id = Guid.NewGuid(), TypeKey = HomeWidgetTypes.ClockTimeDate, Position = 0, IsVisible = true },
            new HomeWidgetInstance { Id = Guid.NewGuid(), TypeKey = HomeWidgetTypes.WeatherCurrent, Position = 1, IsVisible = true }
        ]);
        var layoutChangedCount = 0;
        repo.LayoutChanged += (_, _) => layoutChangedCount++;

        var saver = new HomeShortcutSaver(repo, new NoOpMigration(), NullLogger<HomeShortcutSaver>.Instance);
        var sectionsBefore = await saver.GetTargetSectionsAsync();
        Assert.Empty(sectionsBefore);

        var result = await saver.SaveUrlShortcutAsync(new SaveShortcutRequest(
            Title: "ORF Wetter",
            Url: new Uri("https://wetter.orf.at/"),
            IconPath: "/tmp/icon.png",
            Glyph: Icons.WbSunny,
            AccentColorHex: "#0F766E"));

        Assert.True(result.CreatedNewSection);
        Assert.Equal(1, layoutChangedCount);

        var all = await repo.GetAllAsync();
        Assert.Equal(3, all.Count);
        var created = all.Single(w => w.TypeKey == HomeWidgetTypes.ShortcutsAppIcons);
        Assert.Equal(2, created.Position);
        Assert.True(created.IsVisible);

        var cfg = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>(created.ConfigJson);
        var item = Assert.Single(cfg.Items);
        Assert.Equal(ShortcutIconKind.Url, item.Kind);
        Assert.Equal("ORF Wetter", item.Title);
        Assert.Equal("https://wetter.orf.at/", item.Url);
        Assert.Equal("/tmp/icon.png", item.IconPath);
        Assert.Equal("#0F766E", item.AccentColorHex);
    }

    [Fact]
    public async Task HomeShortcutSaver_WhenOneSectionExists_AppendsCleanlyAndDetectsDuplicates()
    {
        var widgetId = Guid.NewGuid();
        var existingCfg = new ShortcutIconsWidgetConfig
        {
            SectionTitle = "Meine Links",
            Items =
            [
                new ShortcutIconEntry
                {
                    Id = Guid.NewGuid(),
                    Kind = ShortcutIconKind.Url,
                    Title = "ORF",
                    Url = "https://orf.at/"
                }
            ]
        };

        var repo = new InMemoryWidgetRepo(
        [
            new HomeWidgetInstance
            {
                Id = widgetId,
                TypeKey = HomeWidgetTypes.ShortcutsAppIcons,
                Position = 0,
                IsVisible = true,
                ConfigJson = HomeWidgetConfigSerializer.Serialize(existingCfg)
            }
        ]);

        var saver = new HomeShortcutSaver(repo, new NoOpMigration(), NullLogger<HomeShortcutSaver>.Instance);
        var sections = await saver.GetTargetSectionsAsync(new Uri("https://orf.at"));
        var only = Assert.Single(sections);
        Assert.Equal("Meine Links", only.DisplayTitle);
        Assert.True(only.ContainsUrl);

        var result = await saver.SaveUrlShortcutAsync(new SaveShortcutRequest(
            Title: "Wetter",
            Url: new Uri("https://wetter.orf.at/"),
            TargetWidgetId: widgetId));

        Assert.False(result.CreatedNewSection);
        Assert.Equal(widgetId, result.WidgetId);

        var saved = await repo.GetByIdAsync(widgetId);
        var updatedCfg = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>(saved!.ConfigJson);
        Assert.Equal(2, updatedCfg.Items.Count);
        Assert.Equal("Wetter", updatedCfg.Items[1].Title);
    }

    [Fact]
    public async Task HomeShortcutSaver_WhenMultipleSectionsExist_SavesIntoChosenSection()
    {
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        var repo = new InMemoryWidgetRepo(
        [
            new HomeWidgetInstance
            {
                Id = firstId,
                TypeKey = HomeWidgetTypes.ShortcutsAppIcons,
                Position = 0,
                IsVisible = true,
                ConfigJson = HomeWidgetConfigSerializer.Serialize(new ShortcutIconsWidgetConfig { SectionTitle = "Nachrichten" })
            },
            new HomeWidgetInstance
            {
                Id = secondId,
                TypeKey = HomeWidgetTypes.ShortcutsAppIcons,
                Position = 1,
                IsVisible = true,
                ConfigJson = HomeWidgetConfigSerializer.Serialize(new ShortcutIconsWidgetConfig { SectionTitle = "Wetter & Alltag" })
            }
        ]);

        var saver = new HomeShortcutSaver(repo, new NoOpMigration(), NullLogger<HomeShortcutSaver>.Instance);
        var sections = await saver.GetTargetSectionsAsync();
        Assert.Equal(2, sections.Count);

        var result = await saver.SaveUrlShortcutAsync(new SaveShortcutRequest(
            Title: "ORF Wetter",
            Url: new Uri("https://wetter.orf.at/"),
            TargetWidgetId: secondId));

        Assert.False(result.CreatedNewSection);
        Assert.Equal(secondId, result.WidgetId);

        var first = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>((await repo.GetByIdAsync(firstId))!.ConfigJson);
        var second = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>((await repo.GetByIdAsync(secondId))!.ConfigJson);
        Assert.Empty(first.Items);
        Assert.Single(second.Items);
    }

    [Fact]
    public async Task SharedLinkCoordinator_PromptsForCaregiverPin_WhenPinConfiguredAndLocked()
    {
        var store = new PendingSharedLinkStore();
        var admin = new StubAdminSession { PinConfigured = true, IsAdminUnlocked = false };
        var nav = new StubNavigation();
        var dialogs = new StubDialogs();
        var coordinator = new SharedLinkCoordinator(store, admin, nav, dialogs, NullLogger<SharedLinkCoordinator>.Instance);

        store.SetExternalShare("ORF Wetter - https://wetter.orf.at", null);
        await coordinator.ProcessPendingExternalShareAsync();

        Assert.Equal(Routes.PinEntry, nav.LastPushRoute);
        Assert.NotNull(nav.LastPushParameters);
        Assert.Equal(Routes.MainSaveWebShortcut, nav.LastPushParameters!["returnRoute"]);
        Assert.True(store.TryTakeDraft(out var draft));
        Assert.Equal("https://wetter.orf.at/", draft!.Url.AbsoluteUri);
        Assert.Equal("ORF Wetter", draft.SuggestedTitle);
        Assert.Empty(dialogs.Alerts);
    }

    [Theory]
    [InlineData(true, true)]   // PIN configured and caregiver already unlocked
    [InlineData(false, false)] // No caregiver PIN configured at all
    public async Task SharedLinkCoordinator_OpensSavePageDirectly_WhenUnlockedOrNoPin(bool pinConfigured, bool unlocked)
    {
        var store = new PendingSharedLinkStore();
        var admin = new StubAdminSession { PinConfigured = pinConfigured, IsAdminUnlocked = unlocked };
        var nav = new StubNavigation();
        var dialogs = new StubDialogs();
        var coordinator = new SharedLinkCoordinator(store, admin, nav, dialogs, NullLogger<SharedLinkCoordinator>.Instance);

        store.SetExternalShare("https://orf.at", "ORF Startseite");
        await coordinator.ProcessPendingExternalShareAsync();

        Assert.Equal(Routes.SaveWebShortcut, nav.LastPushRoute);
        Assert.True(store.TryTakeDraft(out var draft));
        Assert.Equal("ORF Startseite", draft!.SuggestedTitle);
    }

    [Fact]
    public async Task SharedLinkCoordinator_ShowsFriendlyAlert_WhenSharedTextHasNoValidUrl()
    {
        var store = new PendingSharedLinkStore();
        var admin = new StubAdminSession { PinConfigured = true, IsAdminUnlocked = true };
        var nav = new StubNavigation();
        var dialogs = new StubDialogs();
        var coordinator = new SharedLinkCoordinator(store, admin, nav, dialogs, NullLogger<SharedLinkCoordinator>.Instance);

        store.SetExternalShare("Nur ein kurzer Gruß ohne Webadresse", null);
        await coordinator.ProcessPendingExternalShareAsync();

        Assert.Null(nav.LastPushRoute);
        var alert = Assert.Single(dialogs.Alerts);
        Assert.Equal(AppResources.SharedLinkNoUrlFound, alert.Message);
    }

    [Fact]
    public async Task SaveWebShortcutViewModel_InitializesDraft_FetchesFavicon_AndSavesIntoSelectedSection()
    {
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        var repo = new InMemoryWidgetRepo(
        [
            new HomeWidgetInstance
            {
                Id = firstId,
                TypeKey = HomeWidgetTypes.ShortcutsAppIcons,
                Position = 0,
                IsVisible = true,
                ConfigJson = HomeWidgetConfigSerializer.Serialize(new ShortcutIconsWidgetConfig
                {
                    SectionTitle = "Erste",
                    Items = [new ShortcutIconEntry { Kind = ShortcutIconKind.Url, Title = "ORF", Url = "https://wetter.orf.at/" }]
                })
            },
            new HomeWidgetInstance
            {
                Id = secondId,
                TypeKey = HomeWidgetTypes.ShortcutsAppIcons,
                Position = 1,
                IsVisible = true,
                ConfigJson = HomeWidgetConfigSerializer.Serialize(new ShortcutIconsWidgetConfig { SectionTitle = "Zweite" })
            }
        ]);

        var saver = new HomeShortcutSaver(repo, new NoOpMigration(), NullLogger<HomeShortcutSaver>.Instance);
        var store = new PendingSharedLinkStore();
        store.SetDraft(new PendingShortcutDraft(new Uri("https://wetter.orf.at/"), "ORF Wetter"));
        var nav = new StubNavigation();
        var dialogs = new StubDialogs();
        var iconSvc = new StubShortcutIconService { NextFaviconPath = "/cache/wetter.png" };

        var vm = new SaveWebShortcutViewModel(
            saver,
            store,
            nav,
            dialogs,
            NullLogger<SaveWebShortcutViewModel>.Instance,
            iconSvc);

        await vm.InitializeAsync();

        Assert.Equal("ORF Wetter", vm.ShortcutTitle);
        Assert.Equal("https://wetter.orf.at/", vm.ShortcutUrl);
        Assert.Equal("/cache/wetter.png", vm.IconPath);
        Assert.True(vm.HasIconImage);
        Assert.True(vm.HasMultipleSections);
        Assert.Equal(2, vm.TargetSections.Count);
        Assert.True(vm.HasDuplicateWarning); // first section already contains wetter.orf.at

        // Switching to the second section clears the duplicate warning.
        vm.TargetSections[1].SelectCommand.Execute(null);
        Assert.False(vm.HasDuplicateWarning);

        await vm.SaveCommand.ExecuteAsync(null);

        Assert.Single(dialogs.Alerts);
        Assert.Equal(1, nav.GoBackCount);
        var secondCfg = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>((await repo.GetByIdAsync(secondId))!.ConfigJson);
        Assert.Single(secondCfg.Items);
        Assert.Equal("ORF Wetter", secondCfg.Items[0].Title);
    }

    [Fact]
    public async Task WebShortcutViewModel_ShowsAddToHomeOnlyWhenCaregiverUnlocked_AndTracksNavigatedSubpage()
    {
        var nav = new StubNavigation();
        var admin = new StubAdminSession { PinConfigured = true, IsAdminUnlocked = false };
        var sharedLinks = new RecordingSharedLinkCoordinator();

        var vm = new WebShortcutViewModel(nav, admin, sharedLinks);
        vm.Activate();
        vm.ApplyParameters("https://orf.at/", "ORF");

        // Senior mode (caregiver locked): button must stay hidden.
        Assert.False(vm.CanSaveToStartPage);

        // Caregiver unlocks -> button appears immediately.
        admin.SetUnlocked(true);
        Assert.True(vm.CanSaveToStartPage);

        // Caregiver navigates to a subpage inside the WebView.
        vm.OnLoadSucceeded("https://wetter.orf.at/wien/");
        Assert.Equal("https://wetter.orf.at/wien/", vm.CurrentUrl?.AbsoluteUri);

        await vm.SaveCurrentPageToStartPageAsync("Wien – wetter.ORF.at");
        Assert.Equal("https://wetter.orf.at/wien/", sharedLinks.LastOpenedUrl?.AbsoluteUri);
        Assert.Equal("Wien – wetter.ORF.at", sharedLinks.LastOpenedTitle);

        // Caregiver locks again -> button disappears immediately.
        admin.SetUnlocked(false);
        Assert.False(vm.CanSaveToStartPage);
        vm.Deactivate();
    }

    [Fact]
    public void XamlAndAndroidManifest_FollowHardRules_ForSaveWebShortcutAndWebShortcutPage()
    {
        var root = FindRepoRoot();

        foreach (var rel in new[] { "Views/SaveWebShortcutPage.xaml", "Views/WebShortcutPage.xaml" })
        {
            var doc = XDocument.Load(Path.Combine(root, rel));
            Assert.DoesNotContain(doc.Descendants(), e => e.Name.LocalName == "FlexLayout");
            Assert.DoesNotContain(doc.Descendants(), e => e.Name.LocalName == "ContentPresenter");
            foreach (var el in doc.Descendants())
            {
                var hasBindingContext = el.Attributes().Any(a => a.Name.LocalName == "BindingContext");
                var hasIsVisible = el.Attributes().Any(a => a.Name.LocalName == "IsVisible");
                Assert.False(hasBindingContext && hasIsVisible, $"{rel} sets BindingContext and IsVisible on {el.Name.LocalName}");
            }
        }

        // Verify WebShortcutPage's caregiver-only header button exists, has >= 48 dp touch target, and binds CanSaveToStartPage.
        var webDoc = XDocument.Load(Path.Combine(root, "Views/WebShortcutPage.xaml"));
        var addBtn = webDoc.Descendants().FirstOrDefault(e =>
            e.Attributes().Any(a => a.Name.LocalName == "Name" && a.Value == "AddToHomeHeaderButton"));
        Assert.NotNull(addBtn);
        Assert.Equal("{Binding CanSaveToStartPage}", addBtn!.Attribute("IsVisible")?.Value);
        Assert.True(int.TryParse(addBtn.Attribute("MinimumHeightRequest")?.Value, out var h) && h >= 48);

        // Verify MainActivity registers ACTION_SEND text/plain and handles both OnCreate and OnNewIntent.
        var mainActivity = File.ReadAllText(Path.Combine(root, "Platforms/Android/MainActivity.cs"));
        Assert.Contains("DataMimeType = \"text/plain\"", mainActivity, StringComparison.Ordinal);
        Assert.Contains("ForwardSharedLink(Intent);", mainActivity, StringComparison.Ordinal);
        Assert.Contains("ForwardSharedLink(intent);", mainActivity, StringComparison.Ordinal);
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Erinnerfant.csproj")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Could not locate Erinnerfant.csproj");
    }

    private sealed class InMemoryWidgetRepo : IHomeWidgetLayoutRepository
    {
        private readonly List<HomeWidgetInstance> _items;

        public InMemoryWidgetRepo(IEnumerable<HomeWidgetInstance> initial)
        {
            _items = initial.ToList();
        }

        public event EventHandler? LayoutChanged;

        public Task<IReadOnlyList<HomeWidgetInstance>> GetAllAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<HomeWidgetInstance>>(_items.OrderBy(i => i.Position).ToList());

        public Task<HomeWidgetInstance?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(_items.FirstOrDefault(i => i.Id == id));

        public Task<HomeWidgetInstance?> GetFirstByTypeAsync(string typeKey, CancellationToken ct = default) =>
            Task.FromResult(_items.OrderBy(i => i.Position).FirstOrDefault(i => i.TypeKey == typeKey));

        public Task<bool> HasAnyAsync(CancellationToken ct = default) => Task.FromResult(_items.Count > 0);

        public Task SaveAsync(HomeWidgetInstance instance, CancellationToken ct = default)
        {
            var idx = _items.FindIndex(i => i.Id == instance.Id);
            if (idx >= 0)
            {
                _items[idx] = instance;
            }
            else
            {
                _items.Add(instance);
            }

            LayoutChanged?.Invoke(this, EventArgs.Empty);
            return Task.CompletedTask;
        }

        public Task ReplaceAllAsync(IReadOnlyList<HomeWidgetInstance> instances, CancellationToken ct = default)
        {
            _items.Clear();
            _items.AddRange(instances);
            LayoutChanged?.Invoke(this, EventArgs.Empty);
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Guid id, CancellationToken ct = default)
        {
            _items.RemoveAll(i => i.Id == id);
            LayoutChanged?.Invoke(this, EventArgs.Empty);
            return Task.CompletedTask;
        }
    }

    private sealed class NoOpMigration : IHomeWidgetMigrationService
    {
        public Task EnsureMigratedAsync(CancellationToken ct = default) => Task.CompletedTask;
        public Task ResetToDefaultAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class StubAdminSession : IAdminSessionService
    {
        public bool PinConfigured { get; set; }
        public bool IsAdminUnlocked { get; set; }
        public event EventHandler? StateChanged;

        public void SetUnlocked(bool unlocked)
        {
            IsAdminUnlocked = unlocked;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        public Task<bool> IsAdminPinConfiguredAsync() => Task.FromResult(PinConfigured);
        public Task<PinVerificationResult> UnlockAsync(string adminPin) => Task.FromResult(new PinVerificationResult(PinVerificationStatus.Success, 0, TimeSpan.Zero));
        public Task<PinChangeResult> CreateAdminPinAndUnlockAsync(string adminPin) => Task.FromResult(PinChangeResult.Saved);
        public void Lock(AdminLockReason reason) => SetUnlocked(false);
        public void CheckInactivity() { }
    }

    private sealed class StubNavigation : INavigationService
    {
        public string? LastPushRoute { get; private set; }
        public IDictionary<string, object>? LastPushParameters { get; private set; }
        public int GoBackCount { get; private set; }

        public Task GoToAsync(string route) => Task.CompletedTask;

        public Task PushAsync(string route, IDictionary<string, object>? parameters = null)
        {
            LastPushRoute = route;
            LastPushParameters = parameters;
            return Task.CompletedTask;
        }

        public Task ReplaceAsync(string route, IDictionary<string, object>? parameters = null) => Task.CompletedTask;

        public Task GoBackAsync()
        {
            GoBackCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class StubDialogs : IDialogService
    {
        public List<(string Title, string Message)> Alerts { get; } = new();

        public Task AlertAsync(string title, string message, string cancel)
        {
            Alerts.Add((title, message));
            return Task.CompletedTask;
        }

        public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel) => Task.FromResult(true);
        public Task<string?> ChooseAsync(string title, string cancel, IReadOnlyList<string> options) => Task.FromResult<string?>(null);
        public Task<string?> PromptAsync(string title, string message, string accept, string cancel, string? initialValue = null) => Task.FromResult<string?>(null);
    }

    private sealed class StubShortcutIconService : IShortcutIconService
    {
        public string? NextFaviconPath { get; set; }

        public Task<string?> FetchAndCacheFaviconAsync(Uri pageUri, CancellationToken cancellationToken = default) =>
            Task.FromResult(NextFaviconPath);

        public Task<string?> ImportLocalPhotoAsync(string sourcePath, CancellationToken cancellationToken = default) =>
            Task.FromResult<string?>(null);

        public Task<string?> ImportPhotoStreamAsync(Stream sourceStream, string? fileName, CancellationToken cancellationToken = default) =>
            Task.FromResult<string?>(null);

        public void DeleteIconIfOwned(string? iconPath) { }
    }

    private sealed class RecordingSharedLinkCoordinator : ISharedLinkCoordinator
    {
        public Uri? LastOpenedUrl { get; private set; }
        public string? LastOpenedTitle { get; private set; }

        public Task ProcessPendingExternalShareAsync() => Task.CompletedTask;

        public Task OpenSaveFlowAsync(Uri url, string? suggestedTitle)
        {
            LastOpenedUrl = url;
            LastOpenedTitle = suggestedTitle;
            return Task.CompletedTask;
        }
    }
}
