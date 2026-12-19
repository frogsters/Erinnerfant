using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Xml.Linq;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Resources;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.HomeWidgets;
using Erinnerfant.Services.HomeWidgets.Providers;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Links;
using Erinnerfant.ViewModels.HomeWidgets;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Erinnerfant.Tests;

/// <summary>
/// Unit and XAML verification tests for arrangeable internal app icons and custom URL shortcuts
/// on the start page (issue #160).
/// </summary>
public sealed class Issue160ShortcutAppIconsTests : IDisposable
{
    private readonly string _tempDir;

    public Issue160ShortcutAppIconsTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "erinnerfant-issue160-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Ignore cleanup race on temp directory.
        }
    }

    [Theory]
    [InlineData("orf.at", "https://orf.at/")]
    [InlineData("wetter.orf.at/wien", "https://wetter.orf.at/wien")]
    [InlineData("https://zdlry.app/erinnerfant/", "https://zdlry.app/erinnerfant/")]
    [InlineData("http://example.org/news", "http://example.org/news")]
    public void ShortcutUrlValidator_AcceptsAndNormalizesWebUrls(string raw, string expected)
    {
        Assert.True(ShortcutUrlValidator.TryNormalize(raw, out var uri));
        Assert.NotNull(uri);
        Assert.Equal(expected, uri!.AbsoluteUri);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("javascript:alert(1)")]
    [InlineData("file:///etc/passwd")]
    [InlineData("data:text/html,<h1>hi</h1>")]
    [InlineData("mailto:test@example.org")]
    [InlineData("tel:+43123456")]
    [InlineData("not a url")]
    [InlineData("justaword")]
    public void ShortcutUrlValidator_RejectsUnsafeOrInvalidUrls(string? raw)
    {
        Assert.False(ShortcutUrlValidator.TryNormalize(raw, out var uri));
        Assert.Null(uri);
    }

    [Fact]
    public void ShortcutIconsConfig_SerializesAndPreservesMixedOrder()
    {
        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();
        var cfg = new ShortcutIconsWidgetConfig
        {
            SectionTitle = "Meine Lieblinge",
            Items =
            [
                new ShortcutIconEntry
                {
                    Id = id1,
                    Kind = ShortcutIconKind.InternalApp,
                    TargetAppKey = "phone",
                    Title = "Telefon",
                    AccentColorHex = "#2E7D32"
                },
                new ShortcutIconEntry
                {
                    Id = id2,
                    Kind = ShortcutIconKind.Url,
                    Title = "ORF Wetter",
                    Url = "https://wetter.orf.at/",
                    Glyph = Icons.WbSunny,
                    AccentColorHex = "#1D5BBF"
                }
            ]
        };

        var json = HomeWidgetConfigSerializer.Serialize(cfg);
        var restored = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>(json);

        Assert.Equal("Meine Lieblinge", restored.SectionTitle);
        Assert.Equal(2, restored.Items.Count);
        Assert.Equal(id1, restored.Items[0].Id);
        Assert.Equal(ShortcutIconKind.InternalApp, restored.Items[0].Kind);
        Assert.Equal("phone", restored.Items[0].TargetAppKey);
        Assert.Equal(id2, restored.Items[1].Id);
        Assert.Equal(ShortcutIconKind.Url, restored.Items[1].Kind);
        Assert.Equal("https://wetter.orf.at/", restored.Items[1].Url);
    }

    [Fact]
    public async Task Provider_FiltersDisabledInternalApps_AndChunksIntoRowsOfThree()
    {
        var features = new StubFeatures(disabled: [FeatureNames.Games]);
        var nav = new StubNavigation();
        var launcher = new StubShortcutLauncher();
        var provider = new ShortcutsAppIconsWidgetProvider(features, nav, launcher, NullLogger<ShortcutsAppIconsWidgetProvider>.Instance);

        var cfg = new ShortcutIconsWidgetConfig
        {
            SectionTitle = "Schnellstart",
            Items =
            [
                new ShortcutIconEntry { Kind = ShortcutIconKind.InternalApp, TargetAppKey = "phone", Title = "Telefon" },
                new ShortcutIconEntry { Kind = ShortcutIconKind.InternalApp, TargetAppKey = "games", Title = "Spiele" }, // disabled!
                new ShortcutIconEntry { Kind = ShortcutIconKind.InternalApp, TargetAppKey = "diary", Title = "Tagebuch" },
                new ShortcutIconEntry { Kind = ShortcutIconKind.Url, Title = "ORF", Url = "https://orf.at/" },
                new ShortcutIconEntry { Kind = ShortcutIconKind.InternalApp, TargetAppKey = "clock", Title = "Uhr" },
            ]
        };

        var instance = new HomeWidgetInstance
        {
            Id = Guid.NewGuid(),
            TypeKey = HomeWidgetTypes.ShortcutsAppIcons,
            Size = HomeWidgetSize.Wide,
            ConfigJson = HomeWidgetConfigSerializer.Serialize(cfg)
        };

        var availability = await provider.GetAvailabilityAsync(instance);
        Assert.Equal(HomeWidgetAvailability.Available, availability);

        var vm = Assert.IsType<HomeWidgetCardViewModel>(provider.CreateViewModel(instance));
        Assert.True(vm.IsShortcutGrid);
        Assert.False(vm.IsStandardCard);
        Assert.Equal("Schnellstart", vm.Title);
        Assert.Equal(2, vm.ShortcutRows.Count);
        Assert.Equal(3, vm.ShortcutRows[0].Items.Count);
        Assert.Single(vm.ShortcutRows[1].Items);

        // Disabled "games" was filtered out; verify tap actions for internal & URL tiles.
        await vm.ShortcutRows[0].Items[0].OpenCommand.ExecuteAsync(null);
        Assert.Equal(Routes.PhoneTab, nav.LastGoToRoute);

        await vm.ShortcutRows[0].Items[2].OpenCommand.ExecuteAsync(null);
        Assert.Equal("https://orf.at/", launcher.LastUrl);
        Assert.Equal("ORF", launcher.LastTitle);
    }

    [Fact]
    public async Task Provider_ReturnsHiddenNoData_WhenNoActiveShortcutsRemain()
    {
        var features = new StubFeatures(disabled: [FeatureNames.Games]);
        var provider = new ShortcutsAppIconsWidgetProvider(
            features,
            new StubNavigation(),
            new StubShortcutLauncher(),
            NullLogger<ShortcutsAppIconsWidgetProvider>.Instance);

        var instance = new HomeWidgetInstance
        {
            Id = Guid.NewGuid(),
            TypeKey = HomeWidgetTypes.ShortcutsAppIcons,
            Size = HomeWidgetSize.Wide,
            ConfigJson = HomeWidgetConfigSerializer.Serialize(new ShortcutIconsWidgetConfig
            {
                Items =
                [
                    new ShortcutIconEntry { Kind = ShortcutIconKind.InternalApp, TargetAppKey = "games" },
                    new ShortcutIconEntry { Kind = ShortcutIconKind.Url, Title = "Bad", Url = "javascript:alert(1)" }
                ]
            })
        };

        var availability = await provider.GetAvailabilityAsync(instance);
        Assert.Equal(HomeWidgetAvailability.HiddenNoData, availability);
    }

    [Fact]
    public async Task ShortcutLauncher_UsesBrowserNormally_AndInAppPageInKioskMode()
    {
        var kiosk = new StubKiosk { IsActive = false };
        var web = new StubWebLinkLauncher();
        var nav = new StubNavigation();
        var launcher = new ShortcutLauncher(kiosk, web, nav, NullLogger<ShortcutLauncher>.Instance);

        Assert.True(await launcher.OpenUrlAsync("orf.at", "ORF"));
        Assert.Equal("https://orf.at/", web.LastUri?.AbsoluteUri);
        Assert.Null(nav.LastPushRoute);

        kiosk.IsActive = true;
        Assert.True(await launcher.OpenUrlAsync("wetter.orf.at", "ORF Wetter"));
        Assert.Equal(Routes.WebShortcut, nav.LastPushRoute);
        Assert.Equal("https://wetter.orf.at/", nav.LastPushParams?[ShortcutLauncher.UrlParameter]);
        Assert.Equal("ORF Wetter", nav.LastPushParams?[ShortcutLauncher.TitleParameter]);

        Assert.False(await launcher.OpenUrlAsync("javascript:alert(1)", "Bad"));
    }

    [Fact]
    public async Task ShortcutIconService_FetchesAndCachesValidPngFavicon_AndDeletesOwnedOnly()
    {
        var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 73, 72, 68, 82, 0, 0, 0, 1 };
        var handler = new StubHttpHandler(req =>
        {
            if (req.RequestUri!.AbsolutePath == "/")
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("<html><head><link rel='apple-touch-icon' href='/icons/touch.png'></head></html>", Encoding.UTF8, "text/html")
                };
            }

            if (req.RequestUri.AbsolutePath == "/icons/touch.png")
            {
                var content = new ByteArrayContent(pngBytes);
                content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        var svc = new ShortcutIconService(
            new ShortcutIconStorageOptions(_tempDir),
            new HttpClient(handler),
            NullLogger<ShortcutIconService>.Instance);

        var savedPath = await svc.FetchAndCacheFaviconAsync(new Uri("https://example.org/"));
        Assert.NotNull(savedPath);
        Assert.True(File.Exists(savedPath));
        Assert.EndsWith(".png", savedPath!, StringComparison.OrdinalIgnoreCase);

        // Owned file is deleted
        svc.DeleteIconIfOwned(savedPath);
        Assert.False(File.Exists(savedPath));

        // External file outside storage folder is NEVER deleted
        var outsideFile = Path.Combine(Path.GetTempPath(), "outside-" + Guid.NewGuid().ToString("N") + ".png");
        await File.WriteAllBytesAsync(outsideFile, pngBytes);
        try
        {
            svc.DeleteIconIfOwned(outsideFile);
            Assert.True(File.Exists(outsideFile));
        }
        finally
        {
            File.Delete(outsideFile);
        }
    }

    [Fact]
    public async Task ShortcutIconService_RejectsHtmlErrorPageAsFavicon()
    {
        var handler = new StubHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("<html><body>404 Not Found</body></html>", Encoding.UTF8, "text/html")
        });

        var svc = new ShortcutIconService(
            new ShortcutIconStorageOptions(_tempDir),
            new HttpClient(handler),
            NullLogger<ShortcutIconService>.Instance);

        var result = await svc.FetchAndCacheFaviconAsync(new Uri("https://example.org/"));
        Assert.Null(result);
    }

    [Fact]
    public void WebShortcutViewModel_ValidatesUrlsAndNavigationSchemes()
    {
        var vm = new WebShortcutViewModel(new StubNavigation());

        vm.ApplyParameters("orf.at", "ORF");
        Assert.Equal("ORF", vm.Title);
        Assert.Equal("https://orf.at/", vm.TargetUrl?.AbsoluteUri);
        Assert.True(vm.ShowWebView);
        Assert.False(vm.HasError);

        vm.OnLoadFailed();
        Assert.True(vm.HasError);
        Assert.False(vm.ShowWebView);

        Assert.True(WebShortcutViewModel.IsAllowedNavigationUrl("https://orf.at/stories"));
        Assert.True(WebShortcutViewModel.IsAllowedNavigationUrl("http://example.org"));
        Assert.False(WebShortcutViewModel.IsAllowedNavigationUrl("javascript:alert(1)"));
        Assert.False(WebShortcutViewModel.IsAllowedNavigationUrl("file:///etc/passwd"));
    }

    [Fact]
    public void XamlViews_FollowHardLayoutRules_ForShortcutIconsAndWebShortcutPage()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

        foreach (var rel in new[] { "Controls/HomeWidgetHost.xaml", "Views/WebShortcutPage.xaml", "Views/DashboardWidgetSettingsPage.xaml" })
        {
            var doc = XDocument.Load(Path.Combine(root, rel));
            var all = doc.Descendants().ToList();

            Assert.DoesNotContain(all, e => e.Name.LocalName == "FlexLayout");
            Assert.DoesNotContain(all, e => e.Name.LocalName == "ContentPresenter");
            Assert.DoesNotContain(all, e =>
                e.Parent?.Name.LocalName == "Grid"
                && e.Attribute("BindingContext") is not null
                && e.Attribute("IsVisible") is not null);
        }

        var hostDoc = XDocument.Load(Path.Combine(root, "Controls/HomeWidgetHost.xaml"));
        Assert.Contains(hostDoc.Descendants(), e => e.Name.LocalName == "UniformColumnGrid");

        var webDoc = XDocument.Load(Path.Combine(root, "Views/WebShortcutPage.xaml"));
        Assert.Contains(webDoc.Descendants(), e => e.Name.LocalName == "WebView");
    }

    private sealed class StubFeatures(string[]? disabled = null) : IFeatureFlagService
    {
        private readonly HashSet<string> _disabled = new(disabled ?? [], StringComparer.OrdinalIgnoreCase);
        public event EventHandler? FlagsChanged { add { } remove { } }
        public bool IsEnabled(string featureName) => !_disabled.Contains(featureName);
        public bool IsPackageEnabled(string packageKey) => true;
        public IReadOnlyList<FeaturePackageState> GetPackages() => [];
        public Task InitializeAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SetFeatureEnabledAsync(string featureName, bool enabled) => Task.CompletedTask;
        public Task SetPackageEnabledAsync(string packageKey, bool enabled) => Task.CompletedTask;
    }

    private sealed class StubNavigation : INavigationService
    {
        public string? LastGoToRoute { get; private set; }
        public string? LastPushRoute { get; private set; }
        public IDictionary<string, object>? LastPushParams { get; private set; }
        public Task GoToAsync(string route) { LastGoToRoute = route; return Task.CompletedTask; }
        public Task PushAsync(string route, IDictionary<string, object>? parameters = null) { LastPushRoute = route; LastPushParams = parameters; return Task.CompletedTask; }
        public Task ReplaceAsync(string route, IDictionary<string, object>? parameters = null) { LastPushRoute = route; LastPushParams = parameters; return Task.CompletedTask; }
        public Task GoBackAsync() => Task.CompletedTask;
    }

    private sealed class StubShortcutLauncher : IShortcutLauncher
    {
        public string? LastUrl { get; private set; }
        public string? LastTitle { get; private set; }
        public Task<bool> OpenUrlAsync(string? rawUrl, string? title) { LastUrl = rawUrl; LastTitle = title; return Task.FromResult(true); }
    }

    private sealed class StubWebLinkLauncher : IWebLinkLauncher
    {
        public Uri? LastUri { get; private set; }
        public Task<bool> OpenAsync(Uri uri) { LastUri = uri; return Task.FromResult(true); }
    }

    private sealed class StubKiosk : IKioskService
    {
        public bool IsSupported => true;
        public KioskLockState LockState => IsActive ? KioskLockState.Pinned : default;
        public bool IsActive { get; set; }
        public bool IsDefaultHomeApp => false;
        public void OnAppResumed() { }
        public void RequestStartOnNextResume() { }
        public bool TryStart() => true;
        public bool TryStop() => true;
        public void PrepareForExternalApp() { }
        public bool TryOpenHomeSettings() => true;
    }

    private sealed class StubHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }
}
