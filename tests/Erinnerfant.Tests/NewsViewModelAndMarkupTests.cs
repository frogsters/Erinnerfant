using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.News;
using Erinnerfant.Services.Security;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Guards <see cref="NewsSettingsViewModel"/>, <see cref="NewsViewModel"/>, and the XAML markup of the news pages
/// (issue #120).
/// </summary>
public sealed class NewsViewModelAndMarkupTests
{
    [Fact]
    public async Task NewsSettingsViewModel_GroupsDachSourcesAllOff_TogglesAndManagesCustomFeeds()
    {
        var session = new StubAdminSession { IsAdminUnlocked = true };
        var settings = new InMemoryNewsSettingsService();
        var vm = new NewsSettingsViewModel(session, settings, NullLogger<NewsSettingsViewModel>.Instance);

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["derStandard.at", "ORF.at"], vm.AustriaSources.Select(s => s.Name));
        Assert.Equal(["tagesschau.de", "Deutschlandfunk"], vm.GermanySources.Select(s => s.Name));
        Assert.Equal(["SRF News"], vm.SwitzerlandSources.Select(s => s.Name));
        Assert.All(vm.AustriaSources.Concat(vm.GermanySources).Concat(vm.SwitzerlandSources), s => Assert.False(s.IsEnabled));
        Assert.True(vm.ShowsNoCustomFeeds);

        // Opt-in to derStandard.at
        vm.AustriaSources[0].IsEnabled = true;
        Assert.Single(settings.GetEnabledSources());
        Assert.Equal(NewsSourceCatalog.DerStandardId, settings.GetEnabledSources()[0].Id);

        // Validation: missing name
        vm.NewFeedName = "   ";
        vm.NewFeedUrl = "https://example.org/rss.xml";
        await vm.AddCustomFeedCommand.ExecuteAsync(null);
        Assert.Equal(AppResources.NewsCustomFeedNameRequired, vm.ValidationError);

        // Validation: invalid URL
        vm.NewFeedName = "Lokalzeitung";
        vm.NewFeedUrl = "ftp://example.org/rss.xml";
        await vm.AddCustomFeedCommand.ExecuteAsync(null);
        Assert.Equal(AppResources.NewsCustomFeedUrlInvalid, vm.ValidationError);

        // Valid custom feed
        vm.NewFeedUrl = "https://lokal.example.at/feed.xml";
        await vm.AddCustomFeedCommand.ExecuteAsync(null);
        Assert.False(vm.HasValidationError);
        Assert.True(vm.HasCustomFeeds);
        var custom = Assert.Single(vm.CustomFeeds);
        Assert.Equal("Lokalzeitung", custom.Name);
        Assert.True(custom.IsEnabled);

        // Delete custom feed
        custom.RemoveCommand.Execute(null);
        Assert.Empty(vm.CustomFeeds);
        Assert.True(vm.ShowsNoCustomFeeds);
    }

    [Fact]
    public async Task NewsViewModel_ShowsEmptyHintWhenAllOff_AndOpensDirectArticleLinkWithAttribution()
    {
        var settings = new InMemoryNewsSettingsService();
        var articleUri = new Uri("https://www.derstandard.at/story/3000000353244/test");
        var newsService = new StubNewsService(new NewsFeedLoadResult(
            [
                new NewsArticle(
                    "Test-Schlagzeile",
                    "Unveränderter Untertitel",
                    articleUri,
                    new DateTimeOffset(2026, 12, 17, 19, 0, 0, TimeSpan.Zero),
                    NewsSourceCatalog.DerStandardId,
                    "derStandard.at",
                    "Artikel von derStandard.at")
            ],
            ["SRF News"]));
        var navigation = new StubNavigationService();
        var vm = new NewsViewModel(settings, newsService, navigation, NullLogger<NewsViewModel>.Instance);

        // All off by default -> shows empty hint
        await vm.LoadCommand.ExecuteAsync(null);
        Assert.True(vm.ShowsNoSourcesEnabled);
        Assert.False(vm.HasArticles);

        // Enable derStandard.at -> loads articles with attribution and direct link
        settings.SetSourceEnabled(NewsSourceCatalog.DerStandardId, true);
        await vm.LoadCommand.ExecuteAsync(null);

        Assert.False(vm.ShowsNoSourcesEnabled);
        Assert.True(vm.HasArticles);
        Assert.True(vm.HasStatusMessage);
        Assert.Contains("SRF News", vm.StatusMessage, StringComparison.Ordinal);

        var row = Assert.Single(vm.Articles);
        Assert.Equal("Test-Schlagzeile", row.Title);
        Assert.Equal("Unveränderter Untertitel", row.Subtitle);
        Assert.Equal("Artikel von derStandard.at", row.AttributionText);
        Assert.Contains("Artikel von derStandard.at", row.MetaLine, StringComparison.Ordinal);

        await row.OpenCommand.ExecuteAsync(null);
        var pushed = Assert.Single(navigation.Pushed);
        Assert.Equal(Routes.NewsArticle, pushed.Route);
        Assert.Equal(articleUri.AbsoluteUri, pushed.Parameters![NewsArticleNavigation.UrlParameter]);
    }

    [Theory]
    [InlineData("Views/NewsSettingsPage.xaml")]
    [InlineData("Views/NewsPage.xaml")]
    [InlineData("Views/NewsArticlePage.xaml")]
    public void NewsPages_AvoidFlexLayoutAndAvoidBindingContextWithIsVisibleOnGridChildren(string relativePath)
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

    private sealed class StubAdminSession : IAdminSessionService
    {
        public bool IsAdminUnlocked { get; set; }
        public event EventHandler? StateChanged { add { } remove { } }
        public Task<bool> IsAdminPinConfiguredAsync() => Task.FromResult(true);
        public Task<PinVerificationResult> UnlockAsync(string adminPin) => throw new NotSupportedException();
        public Task<PinChangeResult> CreateAdminPinAndUnlockAsync(string adminPin) => throw new NotSupportedException();
        public void Lock(AdminLockReason reason) => IsAdminUnlocked = false;

        public void CheckInactivity()
        {
        }
    }

    private sealed class InMemoryNewsSettingsService : INewsSettingsService
    {
        private readonly HashSet<string> _enabledPreconfigured = new(StringComparer.Ordinal);
        private readonly List<NewsSource> _custom = [];

        public event EventHandler? Changed;

        public IReadOnlyList<NewsSource> GetAllSources() =>
            NewsSourceCatalog.Preconfigured
                .Select(s => s with { IsEnabled = _enabledPreconfigured.Contains(s.Id) })
                .Concat(_custom)
                .ToList();

        public IReadOnlyList<NewsSource> GetEnabledSources() =>
            GetAllSources().Where(s => s.IsEnabled).ToList();

        public void SetSourceEnabled(string sourceId, bool isEnabled)
        {
            if (NewsSourceCatalog.FindById(sourceId) is not null)
            {
                if (isEnabled) _enabledPreconfigured.Add(sourceId);
                else _enabledPreconfigured.Remove(sourceId);
                Changed?.Invoke(this, EventArgs.Empty);
                return;
            }

            var idx = _custom.FindIndex(c => c.Id == sourceId);
            if (idx >= 0)
            {
                _custom[idx] = _custom[idx] with { IsEnabled = isEnabled };
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }

        public NewsSource AddCustomFeed(string name, string feedUrl)
        {
            var created = new NewsSource($"custom-{_custom.Count + 1}", name.Trim(), feedUrl.Trim(), NewsCountry.Custom, false, true, name.Trim());
            _custom.Add(created);
            Changed?.Invoke(this, EventArgs.Empty);
            return created;
        }

        public bool RemoveCustomFeed(string sourceId) =>
            _custom.RemoveAll(c => c.Id == sourceId) > 0;
    }

    private sealed class StubNewsService(NewsFeedLoadResult result) : INewsService
    {
        public Task<NewsFeedLoadResult> LoadArticlesAsync(int maxArticlesPerSource = 15, CancellationToken cancellationToken = default) =>
            Task.FromResult(result);
    }

    private sealed class StubNavigationService : INavigationService
    {
        public List<(string Route, IDictionary<string, object>? Parameters)> Pushed { get; } = [];
        public Task GoToAsync(string route) => Task.CompletedTask;
        public Task PushAsync(string route, IDictionary<string, object>? parameters = null)
        {
            Pushed.Add((route, parameters));
            return Task.CompletedTask;
        }
        public Task ReplaceAsync(string route, IDictionary<string, object>? parameters = null) => Task.CompletedTask;
        public Task GoBackAsync() => Task.CompletedTask;
    }
}
