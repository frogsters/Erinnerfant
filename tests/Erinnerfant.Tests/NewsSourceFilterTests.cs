using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.News;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Guards the source filter chips on the news page: chip list building, visibility threshold,
/// in-memory filtering, fallback to "Alle", and the markup (issue #122).
/// </summary>
public sealed class NewsSourceFilterTests
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2009/xaml";

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(5, true)]
    public void ShouldShowChips_OnlyFromTwoEnabledSources(int count, bool expected)
    {
        Assert.Equal(expected, NewsSourceFilter.ShouldShowChips(count));
    }

    [Fact]
    public void BuildChips_StartsWithAlle_ThenEveryEnabledSourceInOrder()
    {
        var chips = NewsSourceFilter.BuildChips([Source("a", "derStandard.at"), Source("c", "Lokalzeitung")], "Alle");

        Assert.Equal(["Alle", "derStandard.at", "Lokalzeitung"], chips.Select(c => c.Label));
        Assert.Equal([null, "a", "c"], chips.Select(c => c.SourceId));
    }

    [Fact]
    public void BuildChips_IsEmptyForFewerThanTwoSources()
    {
        Assert.Empty(NewsSourceFilter.BuildChips([], "Alle"));
        Assert.Empty(NewsSourceFilter.BuildChips([Source("a", "derStandard.at")], "Alle"));
    }

    [Fact]
    public void ResolveSelection_FallsBackToAlle_WhenSourceIsDisabledOrChipsAreHidden()
    {
        var two = new[] { Source("a", "A"), Source("b", "B") };

        Assert.Equal("b", NewsSourceFilter.ResolveSelection("b", two));
        Assert.Null(NewsSourceFilter.ResolveSelection("gone", two));
        Assert.Null(NewsSourceFilter.ResolveSelection(null, two));
        Assert.Null(NewsSourceFilter.ResolveSelection("a", [Source("a", "A")]));
    }

    [Fact]
    public void Apply_KeepsOnlyArticlesOfTheSelectedSource()
    {
        var articles = new[] { ("a", 1), ("b", 2), ("a", 3) };

        Assert.Equal([1, 3], NewsSourceFilter.Apply(articles, a => a.Item1, "a").Select(a => a.Item2));
        Assert.Equal(3, NewsSourceFilter.Apply(articles, a => a.Item1, null).Count);
    }

    [Fact]
    public async Task NewsViewModel_HidesChipsForOneSource_AndShowsThemForTwo()
    {
        var settings = new InMemoryNewsSettingsService();
        var vm = CreateViewModel(settings, new CountingNewsService());

        settings.SetSourceEnabled(NewsSourceCatalog.DerStandardId, true);
        await vm.LoadCommand.ExecuteAsync(null);
        Assert.False(vm.ShowsFilterChips);
        Assert.Empty(vm.FilterChips);

        settings.SetSourceEnabled(NewsSourceCatalog.OrfId, true);
        await vm.LoadCommand.ExecuteAsync(null);
        Assert.True(vm.ShowsFilterChips);
        Assert.Equal(["Alle", "derStandard.at", "ORF.at"], vm.FilterChips.Select(c => c.Label));
        Assert.True(vm.FilterChips[0].IsSelected);
        Assert.Null(vm.SelectedSourceId);
    }

    [Fact]
    public async Task NewsViewModel_FiltersLoadedArticlesInMemory_WithoutRefetching()
    {
        var settings = new InMemoryNewsSettingsService();
        settings.SetSourceEnabled(NewsSourceCatalog.DerStandardId, true);
        settings.SetSourceEnabled(NewsSourceCatalog.OrfId, true);
        var news = new CountingNewsService();
        var vm = CreateViewModel(settings, news);
        await vm.LoadCommand.ExecuteAsync(null);
        Assert.Equal(3, vm.Articles.Count);

        await vm.FilterChips.Single(c => c.SourceId == NewsSourceCatalog.OrfId).SelectCommand.ExecuteAsync(null);

        Assert.Equal(1, news.LoadCount);
        Assert.Equal(NewsSourceCatalog.OrfId, vm.SelectedSourceId);
        Assert.Equal("ORF-Meldung", Assert.Single(vm.Articles).Title);
        Assert.Equal(NewsSourceCatalog.OrfId, Assert.Single(vm.FilterChips, c => c.IsSelected).SourceId);
        Assert.True(vm.HasArticles);

        await vm.FilterChips[0].SelectCommand.ExecuteAsync(null);
        Assert.Equal(3, vm.Articles.Count);
        Assert.Null(vm.SelectedSourceId);
        Assert.Equal(1, news.LoadCount);
    }

    [Fact]
    public async Task NewsViewModel_ShowsFriendlyHint_WhenSelectedSourceHasNoArticles()
    {
        var settings = new InMemoryNewsSettingsService();
        settings.SetSourceEnabled(NewsSourceCatalog.DerStandardId, true);
        var custom = settings.AddCustomFeed("Leere Quelle", "https://leer.example.at/feed.xml");
        var vm = CreateViewModel(settings, new CountingNewsService());
        await vm.LoadCommand.ExecuteAsync(null);

        await vm.FilterChips.Single(c => c.SourceId == custom.Id).SelectCommand.ExecuteAsync(null);

        Assert.Empty(vm.Articles);
        Assert.False(vm.HasArticles);
        Assert.True(vm.ShowsNoArticlesForFilter);
        Assert.False(vm.ShowsNoArticles);
        Assert.False(string.IsNullOrWhiteSpace(AppResources.NewsNoArticlesForSourceHint));
    }

    [Fact]
    public async Task NewsViewModel_FallsBackToAlle_WhenSelectedSourceIsDisabledAfterReload()
    {
        var settings = new InMemoryNewsSettingsService();
        settings.SetSourceEnabled(NewsSourceCatalog.DerStandardId, true);
        settings.SetSourceEnabled(NewsSourceCatalog.OrfId, true);
        var vm = CreateViewModel(settings, new CountingNewsService());
        await vm.LoadCommand.ExecuteAsync(null);
        await vm.FilterChips.Single(c => c.SourceId == NewsSourceCatalog.OrfId).SelectCommand.ExecuteAsync(null);
        Assert.Equal(NewsSourceCatalog.OrfId, vm.SelectedSourceId);

        settings.SetSourceEnabled(NewsSourceCatalog.OrfId, false);
        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Null(vm.SelectedSourceId);
        Assert.False(vm.ShowsFilterChips);
        Assert.Equal(3, vm.Articles.Count);
        Assert.False(vm.ShowsNoArticlesForFilter);
    }

    [Fact]
    public async Task NewsViewModel_KeepsSelectedSource_WhenItStaysEnabledAfterReload()
    {
        var settings = new InMemoryNewsSettingsService();
        settings.SetSourceEnabled(NewsSourceCatalog.DerStandardId, true);
        settings.SetSourceEnabled(NewsSourceCatalog.OrfId, true);
        var vm = CreateViewModel(settings, new CountingNewsService());
        await vm.LoadCommand.ExecuteAsync(null);
        await vm.FilterChips.Single(c => c.SourceId == NewsSourceCatalog.DerStandardId).SelectCommand.ExecuteAsync(null);

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(NewsSourceCatalog.DerStandardId, vm.SelectedSourceId);
        Assert.Equal(2, vm.Articles.Count);
        Assert.Equal(NewsSourceCatalog.DerStandardId, Assert.Single(vm.FilterChips, c => c.IsSelected).SourceId);
    }

    [Fact]
    public void NewsPage_ChipRowScrollsSidewaysInOneRow_AndReusesTheDiaryChipStyle()
    {
        var page = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/NewsPage.xaml")).Descendants().ToList();

        var row = Assert.Single(page, e => e.Name.LocalName == "ScrollView" && (string?)e.Attribute("Orientation") == "Horizontal");
        Assert.Equal("Never", (string?)row.Attribute("HorizontalScrollBarVisibility"));
        Assert.Equal("{Binding ShowsFilterChips}", (string?)row.Attribute("IsVisible"));
        var stack = Assert.Single(row.Elements(), e => e.Name.LocalName == "HorizontalStackLayout");
        Assert.Equal("{Binding FilterChips}", (string?)stack.Attribute("BindableLayout.ItemsSource"));
        var chip = Assert.Single(stack.Descendants(), e => e.Name.LocalName == "Button");
        Assert.Equal("{StaticResource FilterChipButton}", (string?)chip.Attribute("Style"));

        var diary = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/DiaryPage.xaml")).Descendants();
        Assert.Contains(diary, e => e.Name.LocalName == "Button" && (string?)e.Attribute("Style") == "{StaticResource FilterChipButton}");

        var styles = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")).Descendants();
        var style = Assert.Single(styles, e => (string?)e.Attribute(Xaml + "Key") == "FilterChipButton");
        Assert.Contains(style.Elements(), s => (string?)s.Attribute("Property") == "FontSize" && (string?)s.Attribute("Value") == "{DynamicResource FontSizeSecondary}");
        Assert.Contains(style.Elements(), s => (string?)s.Attribute("Property") == "LineBreakMode" && (string?)s.Attribute("Value") == "NoWrap");

        // The chip row sits above the article list.
        var list = Assert.Single(page, e => (string?)e.Attribute("BindableLayout.ItemsSource") == "{Binding Articles}");
        Assert.True(page.IndexOf(row) < page.IndexOf(list));
        Assert.Contains(page, e => (string?)e.Attribute("IsVisible") == "{Binding ShowsNoArticlesForFilter}");
    }

    private static NewsSource Source(string id, string name) =>
        new(id, name, "https://example.org/rss", NewsCountry.Custom, false, true, name);

    private static NewsViewModel CreateViewModel(INewsSettingsService settings, INewsService news) =>
        new(settings, news, new StubNavigationService(), NullLogger<NewsViewModel>.Instance);

    private static NewsArticle Article(string title, string sourceId, string sourceName) =>
        new(title, string.Empty, new Uri($"https://example.org/{Uri.EscapeDataString(title)}"), null, sourceId, sourceName, $"Artikel von {sourceName}");

    private sealed class CountingNewsService : INewsService
    {
        public int LoadCount { get; private set; }

        public Task<NewsFeedLoadResult> LoadArticlesAsync(int maxArticlesPerSource = 15, CancellationToken cancellationToken = default)
        {
            LoadCount++;
            return Task.FromResult(new NewsFeedLoadResult(
                [
                    Article("Standard 1", NewsSourceCatalog.DerStandardId, "derStandard.at"),
                    Article("ORF-Meldung", NewsSourceCatalog.OrfId, "ORF.at"),
                    Article("Standard 2", NewsSourceCatalog.DerStandardId, "derStandard.at")
                ],
                []));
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

        public IReadOnlyList<NewsSource> GetEnabledSources() => GetAllSources().Where(s => s.IsEnabled).ToList();

        public void SetSourceEnabled(string sourceId, bool isEnabled)
        {
            if (isEnabled) _enabled.Add(sourceId);
            else _enabled.Remove(sourceId);
            var idx = _custom.FindIndex(c => c.Id == sourceId);
            if (idx >= 0) _custom[idx] = _custom[idx] with { IsEnabled = isEnabled };
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public NewsSource AddCustomFeed(string name, string feedUrl)
        {
            var created = new NewsSource($"custom-{_custom.Count + 1}", name, feedUrl, NewsCountry.Custom, false, true, name);
            _custom.Add(created);
            _enabled.Add(created.Id);
            return created;
        }

        public bool RemoveCustomFeed(string sourceId) => _custom.RemoveAll(c => c.Id == sourceId) > 0;
    }

    private sealed class StubNavigationService : INavigationService
    {
        public Task GoToAsync(string route) => Task.CompletedTask;
        public Task PushAsync(string route, IDictionary<string, object>? parameters = null) => Task.CompletedTask;
        public Task ReplaceAsync(string route, IDictionary<string, object>? parameters = null) => Task.CompletedTask;
        public Task GoBackAsync() => Task.CompletedTask;
    }
}
