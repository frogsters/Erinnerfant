using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Apps;
using Erinnerfant.Services.Home;
using Erinnerfant.Services.Links;
using Erinnerfant.Services.News;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Verifies the built-in news article view (preview image without placeholder, text zoom, domain restriction in
/// normal and kiosk mode), site tiles, and XAML markup guards (issue #123).
/// </summary>
public sealed class NewsArticleTests
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2009/xaml";

    [Fact]
    public void NewsArticleViewModel_PreviewImageVisibleOnlyWhenValid_AndCollapsesOnFailure()
    {
        var vm = CreateArticleViewModel();

        // Article WITH preview image -> visible
        vm.Initialize(
            new Uri("https://www.derstandard.at/story/123"),
            "Schlagzeile",
            "derStandard.at",
            new Uri("https://i.ds.at/full800.jpg"));

        Assert.True(vm.ShowPreviewImage);
        Assert.Equal(new Uri("https://i.ds.at/full800.jpg"), vm.PreviewImageUrl);

        // Failing image load collapses cleanly (no placeholder)
        vm.OnPreviewImageLoadFailed();
        Assert.False(vm.ShowPreviewImage);

        // Article WITHOUT preview image (e.g. ORF.at) -> no placeholder
        vm.Initialize(
            new Uri("https://orf.at/stories/3451314/"),
            "ORF Meldung",
            "ORF.at",
            previewImageUrl: null);

        Assert.False(vm.ShowPreviewImage);
        Assert.Null(vm.PreviewImageUrl);
    }

    [Fact]
    public void NewsArticleViewModel_TextZoomStartsFromAppTextScale_AndStepsWithinBounds()
    {
        var vm = CreateArticleViewModel(textScale: TextScale.Large);
        Assert.Equal(120, vm.TextZoomPercent);
        Assert.True(vm.CanIncreaseTextSize);
        Assert.True(vm.CanDecreaseTextSize);

        vm.IncreaseTextSizeCommand.Execute(null);
        Assert.Equal(135, vm.TextZoomPercent);

        for (var i = 0; i < 10; i++)
        {
            vm.IncreaseTextSizeCommand.Execute(null);
        }

        Assert.Equal(NewsArticleTextZoom.MaxZoomPercent, vm.TextZoomPercent);
        Assert.False(vm.CanIncreaseTextSize);

        for (var i = 0; i < 20; i++)
        {
            vm.DecreaseTextSizeCommand.Execute(null);
        }

        Assert.Equal(NewsArticleTextZoom.MinZoomPercent, vm.TextZoomPercent);
        Assert.False(vm.CanDecreaseTextSize);
    }

    [Fact]
    public async Task NewsArticleViewModel_RestrictsDomain_OpensExternallyNormally_AndBlocksInKioskMode()
    {
        var externalPolicy = new StubExternalAppPolicy { AreExternalAppsAllowed = true };
        var webLinks = new StubWebLinkLauncher();
        var vm = CreateArticleViewModel(externalPolicy: externalPolicy, webLinks: webLinks);

        vm.Initialize(
            new Uri("https://www.derstandard.at/story/123"),
            "Titel",
            "derStandard.at");

        // Same domain & subdomain -> stay in WebView
        Assert.Equal(NewsWebNavigationDecision.AllowInWebView, vm.EvaluateNavigation(new Uri("https://mobil.derstandard.at/story/456")));
        Assert.False(vm.HasNavigationNotice);

        // External domain while NOT in kiosk mode -> OpenExternally
        var externalUri = new Uri("https://example.org/other");
        Assert.Equal(NewsWebNavigationDecision.OpenExternally, vm.EvaluateNavigation(externalUri));
        await vm.OpenExternalLinkCommand.ExecuteAsync(externalUri);
        Assert.Equal(externalUri, Assert.Single(webLinks.Opened));

        // External domain while IN kiosk mode -> Block with friendly notice, never calls IWebLinkLauncher
        externalPolicy.AreExternalAppsAllowed = false;
        Assert.Equal(NewsWebNavigationDecision.Block, vm.EvaluateNavigation(externalUri));
        Assert.Equal(AppResources.NewsArticleExternalLinkBlocked, vm.NavigationNotice);
        await vm.OpenExternalLinkCommand.ExecuteAsync(externalUri);
        Assert.Single(webLinks.Opened);
    }

    [Fact]
    public async Task NewsArticleViewModel_HandlesLoadErrorRetryAndNavigationButtons()
    {
        var nav = new StubNavigationService();
        var home = new StubHomeNavigationService();
        var vm = CreateArticleViewModel(navigation: nav, homeNavigation: home);

        vm.Initialize(new Uri("https://orf.at/"), "ORF.at", "ORF.at");
        Assert.True(vm.IsLoading);
        Assert.True(vm.ShowWebView);

        vm.OnNavigationCompleted(succeeded: false);
        Assert.False(vm.IsLoading);
        Assert.True(vm.HasLoadError);
        Assert.False(vm.ShowWebView);

        var versionBefore = vm.ReloadVersion;
        vm.RetryCommand.Execute(null);
        Assert.False(vm.HasLoadError);
        Assert.True(vm.IsLoading);
        Assert.True(vm.ShowWebView);
        Assert.Equal(versionBefore + 1, vm.ReloadVersion);

        await vm.CloseCommand.ExecuteAsync(null);
        Assert.Equal(1, nav.BackCount);

        await vm.GoHomeCommand.ExecuteAsync(null);
        Assert.Equal(1, home.HomeCount);
    }

    [Fact]
    public async Task NewsViewModel_BuildsSiteTilesAndNavigatesToArticleViewFromTilesAndArticles()
    {
        var settings = new InMemoryNewsSettingsService();
        settings.SetSourceEnabled(NewsSourceCatalog.DerStandardId, true);
        settings.SetSourceEnabled(NewsSourceCatalog.OrfId, true);
        settings.AddCustomFeed("Lokalzeitung", "https://lokal.example.at/rss/news.xml");

        var articleWithImage = new NewsArticle(
            "Mit Bild",
            "Teaser",
            new Uri("https://www.derstandard.at/story/1"),
            DateTimeOffset.UtcNow,
            NewsSourceCatalog.DerStandardId,
            "derStandard.at",
            "Artikel von derStandard.at",
            new Uri("https://i.ds.at/800.jpg"));
        var articleWithoutImage = new NewsArticle(
            "Ohne Bild",
            string.Empty,
            new Uri("https://orf.at/stories/2/"),
            DateTimeOffset.UtcNow,
            NewsSourceCatalog.OrfId,
            "ORF.at",
            "ORF.at",
            ImageUrl: null);

        var nav = new StubNavigationService();
        var vm = new NewsViewModel(
            settings,
            new StubNewsService(new NewsFeedLoadResult([articleWithImage, articleWithoutImage], [])),
            nav,
            NullLogger<NewsViewModel>.Instance);

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.HasSourceTiles);
        Assert.Equal(["derStandard.at", "ORF.at", "Lokalzeitung"], vm.SourceTiles.Select(t => t.Name));
        Assert.Equal(new Uri("https://www.derstandard.at/"), vm.SourceTiles[0].HomepageUri);
        Assert.Equal(new Uri("https://orf.at/"), vm.SourceTiles[1].HomepageUri);
        Assert.Equal(new Uri("https://lokal.example.at/"), vm.SourceTiles[2].HomepageUri);
        Assert.Equal(2, vm.SourceTileRows.Count);
        Assert.True(vm.SourceTileRows[0].HasSecond);
        Assert.False(vm.SourceTileRows[1].HasSecond);

        // Tap site tile -> opens homepage in NewsArticlePage without preview image
        await vm.SourceTiles[1].OpenCommand.ExecuteAsync(null);
        var tileNav = nav.Pushed[0];
        Assert.Equal(Routes.NewsArticle, tileNav.Route);
        Assert.Equal("https://orf.at/", tileNav.Parameters![NewsArticleNavigation.UrlParameter]);
        Assert.Equal("orf.at", tileNav.Parameters[NewsArticleNavigation.AllowedDomainParameter]);
        Assert.False(tileNav.Parameters.ContainsKey(NewsArticleNavigation.ImageUrlParameter));

        // Tap article WITH image -> passes imageUrl
        await vm.Articles[0].OpenCommand.ExecuteAsync(null);
        var withImgNav = nav.Pushed[1];
        Assert.Equal(Routes.NewsArticle, withImgNav.Route);
        Assert.Equal("https://i.ds.at/800.jpg", withImgNav.Parameters![NewsArticleNavigation.ImageUrlParameter]);

        // Tap article WITHOUT image -> omits imageUrl
        await vm.Articles[1].OpenCommand.ExecuteAsync(null);
        var withoutImgNav = nav.Pushed[2];
        Assert.Equal(Routes.NewsArticle, withoutImgNav.Route);
        Assert.False(withoutImgNav.Parameters!.ContainsKey(NewsArticleNavigation.ImageUrlParameter));
    }

    [Fact]
    public void NewsArticlePage_And_NewsPage_MarkupAndRegistrationAreWiredCleanly()
    {
        var articlePage = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/NewsArticlePage.xaml")).Descendants().ToList();
        Assert.Equal("False", (string?)articlePage[0].Attribute("Shell.NavBarIsVisible"));
        Assert.Single(articlePage, e => e.Name.LocalName == "WebView");

        var previewBorder = Assert.Single(articlePage, e => (string?)e.Attribute(Xaml + "Name") == "PreviewImageContainer");
        Assert.Equal("{Binding ShowPreviewImage}", (string?)previewBorder.Attribute("IsVisible"));
        Assert.Single(previewBorder.Descendants(), e => e.Name.LocalName == "Image");

        Assert.Single(articlePage, e => (string?)e.Attribute(Xaml + "Name") == "BackButton");
        Assert.Single(articlePage, e => (string?)e.Attribute(Xaml + "Name") == "HomeButton");
        Assert.Single(articlePage, e => (string?)e.Attribute(Xaml + "Name") == "ZoomOutButton");
        Assert.Single(articlePage, e => (string?)e.Attribute(Xaml + "Name") == "ZoomInButton");

        var newsPage = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/NewsPage.xaml")).Descendants().ToList();
        var tilesSection = Assert.Single(newsPage, e => (string?)e.Attribute(Xaml + "Name") == "NewsSiteTilesSection");
        var chipRow = Assert.Single(newsPage, e => (string?)e.Attribute(Xaml + "Name") == "NewsFilterChipRow");
        Assert.True(newsPage.IndexOf(tilesSection) < newsPage.IndexOf(chipRow));

        var shellCode = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Shell", "AppShell.xaml.cs"));
        Assert.Contains("Routes.NewsArticle", shellCode, StringComparison.Ordinal);

        var mauiProgram = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MauiProgram.cs"));
        Assert.Contains("AddTransient<NewsArticleViewModel>", mauiProgram, StringComparison.Ordinal);
        Assert.Contains("AddTransient<NewsArticlePage>", mauiProgram, StringComparison.Ordinal);
    }

    private static NewsArticleViewModel CreateArticleViewModel(
        TextScale textScale = TextScale.Normal,
        StubNavigationService? navigation = null,
        StubHomeNavigationService? homeNavigation = null,
        StubWebLinkLauncher? webLinks = null,
        StubExternalAppPolicy? externalPolicy = null) =>
        new(
            navigation ?? new StubNavigationService(),
            homeNavigation ?? new StubHomeNavigationService(),
            webLinks ?? new StubWebLinkLauncher(),
            externalPolicy ?? new StubExternalAppPolicy { AreExternalAppsAllowed = true },
            new StubSettingsService(new AppSettings { TextScale = textScale }),
            NullLogger<NewsArticleViewModel>.Instance);

    private sealed class StubNavigationService : INavigationService
    {
        public List<(string Route, IDictionary<string, object>? Parameters)> Pushed { get; } = [];
        public int BackCount { get; private set; }
        public Task GoToAsync(string route) => Task.CompletedTask;
        public Task PushAsync(string route, IDictionary<string, object>? parameters = null)
        {
            Pushed.Add((route, parameters));
            return Task.CompletedTask;
        }
        public Task ReplaceAsync(string route, IDictionary<string, object>? parameters = null) => Task.CompletedTask;
        public Task GoBackAsync()
        {
            BackCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class StubHomeNavigationService : IHomeNavigationService
    {
        public int HomeCount { get; private set; }
        public Task GoHomeAsync()
        {
            HomeCount++;
            return Task.CompletedTask;
        }

        public Task ApplyPendingHomeAsync() => Task.CompletedTask;
    }

    private sealed class StubWebLinkLauncher : IWebLinkLauncher
    {
        public List<Uri> Opened { get; } = [];
        public Task<bool> OpenAsync(Uri uri)
        {
            Opened.Add(uri);
            return Task.FromResult(true);
        }
    }

    private sealed class StubExternalAppPolicy : IExternalAppPolicy
    {
        public bool AreExternalAppsAllowed { get; set; } = true;
        public event EventHandler? Changed { add { } remove { } }
    }

    private sealed class StubSettingsService(AppSettings current) : ISettingsService
    {
        public AppSettings Current { get; private set; } = current;
        public event EventHandler<AppSettings>? Changed;
        public void Save(AppSettings settings)
        {
            Current = settings;
            Changed?.Invoke(this, settings);
        }
    }

    private sealed class InMemoryNewsSettingsService : INewsSettingsService
    {
        private readonly HashSet<string> _enabled = new(StringComparer.Ordinal);
        private readonly List<NewsSource> _custom = [];
        public event EventHandler? Changed;

        public IReadOnlyList<NewsSource> GetAllSources() =>
            NewsSourceCatalog.Preconfigured
                .Select(s => s with { IsEnabled = _enabled.Contains(s.Id) })
                .Concat(_custom)
                .ToList();

        public IReadOnlyList<NewsSource> GetEnabledSources() =>
            GetAllSources().Where(s => s.IsEnabled).ToList();

        public void SetSourceEnabled(string sourceId, bool isEnabled)
        {
            if (isEnabled) _enabled.Add(sourceId);
            else _enabled.Remove(sourceId);
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public NewsSource AddCustomFeed(string name, string feedUrl)
        {
            var created = new NewsSource($"custom-{_custom.Count + 1}", name, feedUrl, NewsCountry.Custom, false, true, name);
            _custom.Add(created);
            Changed?.Invoke(this, EventArgs.Empty);
            return created;
        }

        public bool RemoveCustomFeed(string sourceId) => _custom.RemoveAll(c => c.Id == sourceId) > 0;
    }

    private sealed class StubNewsService(NewsFeedLoadResult result) : INewsService
    {
        public Task<NewsFeedLoadResult> LoadArticlesAsync(int maxArticlesPerSource = 15, CancellationToken cancellationToken = default) =>
            Task.FromResult(result);
    }
}
