using System.Xml.Linq;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Links;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Issue #145: the privacy policy is shown inside the app and never opens another app.</summary>
public class Issue145DocumentViewerTests
{
    [Theory]
    [InlineData("https://zdlry.app/erinnerfant/datenschutz/", true)]
    [InlineData("https://zdlry.app/impressum/", true)]
    [InlineData("https://www.zdlry.app/erinnerfant/datenschutz/#kontakt", true)]
    [InlineData("http://zdlry.app/", true)]
    [InlineData("about:blank", true)]
    [InlineData("https://example.com/", false)]
    [InlineData("https://zdlry.app.example.com/", false)]
    [InlineData("https://evil-zdlry.app/", false)]
    [InlineData("mailto:erinnerfant@zdlry.app", false)]
    [InlineData("tel:+431234", false)]
    [InlineData("intent://zdlry.app/#Intent;scheme=https;end", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("file:///sdcard/x.html", false)]
    [InlineData("/relative/path", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Policy_AllowsOnlyWebPagesOnTheDocumentHost(string? target, bool expected)
    {
        Assert.Equal(expected, DocumentNavigationPolicy.IsAllowed(target, AppLinks.PrivacyPolicy));
    }

    [Fact]
    public async Task DocumentViewer_PushesTheInAppPageWithUrlAndTitle()
    {
        var navigation = new RecordingNavigation();
        var viewer = new DocumentViewer(navigation, NullLogger<DocumentViewer>.Instance);

        var shown = await viewer.ShowAsync(AppLinks.PrivacyPolicy, "Datenschutzerklärung");

        Assert.True(shown);
        Assert.Equal(Routes.DocumentViewer, navigation.PushedRoute);
        Assert.Equal(AppLinks.PrivacyPolicy.AbsoluteUri, navigation.Parameters![DocumentViewerNavigation.UrlParameter]);
        Assert.Equal("Datenschutzerklärung", navigation.Parameters[DocumentViewerNavigation.TitleParameter]);
    }

    [Fact]
    public async Task DocumentViewer_RefusesNonWebAddressesAndSurvivesNavigationErrors()
    {
        var navigation = new RecordingNavigation();
        var viewer = new DocumentViewer(navigation, NullLogger<DocumentViewer>.Instance);

        Assert.False(await viewer.ShowAsync(new Uri("mailto:erinnerfant@zdlry.app"), "Mail"));
        Assert.Null(navigation.PushedRoute);

        navigation.Throw = true;
        Assert.False(await viewer.ShowAsync(AppLinks.PrivacyPolicy, "Datenschutzerklärung"));
    }

    [Fact]
    public void Flyout_NoLongerShowsThePrivacyPolicy()
    {
        var markup = File.ReadAllText(Path.Combine(RepoRoot(), "Controls", "FlyoutMenu.xaml"));
        var flyout = File.ReadAllText(Path.Combine(RepoRoot(), "ViewModels", "FlyoutViewModel.cs"));

        Assert.DoesNotContain("PrivacyPolicy", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("PrivacyPolicy", flyout, StringComparison.Ordinal);
        Assert.DoesNotContain("IDocumentViewer", flyout, StringComparison.Ordinal);
    }

    [Fact]
    public void CaregiverSettings_ListThePrivacyPolicyInTheSetupAndTestCard()
    {
        var setup = Assert.Single(SettingsGroupCatalog.Sections, s => s.Id == SettingsSections.SetupAndTest);
        var item = Assert.Single(setup.Items.OfType<SettingsDocumentItem>());

        Assert.Same(setup.Items[^1], item);
        Assert.Equal(AppLinks.PrivacyPolicy, item.Document);
        Assert.Equal("NavPrivacyPolicy", item.TitleKey);
        Assert.Equal(5, SettingsGroupCatalog.Sections.Count);
        Assert.Single(
            SettingsGroupCatalog.Sections.SelectMany(s => s.Items).OfType<SettingsDocumentItem>());
    }

    [Fact]
    public async Task CaregiverSettings_OpenThePrivacyPolicyInTheApp()
    {
        var documents = new RecordingDocumentViewer();
        var navigation = new RecordingNavigation();
        var viewModel = new SettingsViewModel(
            new FakeAdminSession(),
            new FakeFeatureFlagService(),
            navigation,
            NullLogger<SettingsViewModel>.Instance,
            documents: documents);
        await viewModel.LoadCommand.ExecuteAsync(null);

        var card = Assert.Single(viewModel.Sections, s => s.Title == AppResources.SettingsSectionSetup);
        Assert.Equal(["Einrichtungsassistent", "Fähigkeiten neu einschätzen", "Demo", "Datenschutzerklärung"], card.Entries.Select(e => e.Title));
        var row = card.Entries[^1];
        Assert.Equal(AppResources.SettingsTilePrivacyHint, row.Subtitle);

        await row.OpenCommand.ExecuteAsync(null);

        Assert.Equal(AppLinks.PrivacyPolicy, documents.Document);
        Assert.Equal("Datenschutzerklärung", documents.Title);
        Assert.Null(navigation.PushedRoute);
    }

    [Fact]
    public async Task CaregiverSettings_DoNotOpenThePrivacyPolicyWhileTheAdminTierIsLocked()
    {
        var documents = new RecordingDocumentViewer();
        var session = new FakeAdminSession();
        var viewModel = new SettingsViewModel(
            session,
            new FakeFeatureFlagService(),
            new RecordingNavigation(),
            NullLogger<SettingsViewModel>.Instance,
            documents: documents);
        await viewModel.LoadCommand.ExecuteAsync(null);
        var row = viewModel.Sections.SelectMany(s => s.Entries).Single(e => e.Title == "Datenschutzerklärung");

        session.Lock(AdminLockReason.Exited);
        await row.OpenCommand.ExecuteAsync(null);

        Assert.Null(documents.Document);
    }

    [Fact]
    public void OnlyTheNewsArticle_StillOpensTheExternalBrowser()
    {
        var root = RepoRoot();
        var callers = Directory.EnumerateFiles(Path.Combine(root, "ViewModels"), "*.cs")
            .Concat(Directory.EnumerateFiles(Path.Combine(root, "Views"), "*.cs"))
            .Where(f => File.ReadAllText(f).Contains("IWebLinkLauncher", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .OrderBy(n => n)
            .ToList();

        Assert.Equal(["NewsArticleViewModel.cs"], callers);
    }

    [Fact]
    public void DocumentPage_HasBackArrowHeaderWebViewLoadingErrorAndRetry()
    {
        var doc = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", "DocumentViewerPage.xaml"));
        var all = doc.Descendants().ToList();

        Assert.Contains(all, e => (string?)e.Attribute("Text") == "{x:Static res:Icons.ChevronLeft}");
        Assert.Contains(all, e => e.Name.LocalName == "WebView");
        Assert.Contains(all, e => e.Name.LocalName == "ActivityIndicator");
        Assert.Contains(all, e => (string?)e.Attribute("Command") == "{Binding RetryCommand}");
        Assert.Contains(all, e => (string?)e.Attribute("IsVisible") == "{Binding HasLoadError}");
        Assert.DoesNotContain(all, e => e.Name.LocalName is "FlexLayout" or "ContentPresenter");
        Assert.DoesNotContain(all, e => e.Attribute("BindingContext") is not null && e.Attribute("IsVisible") is not null);

        var code = File.ReadAllText(Path.Combine(RepoRoot(), "Views", "DocumentViewerPage.xaml.cs"));
        Assert.DoesNotContain("Browser.", code, StringComparison.Ordinal);
        Assert.DoesNotContain("Launcher.", code, StringComparison.Ordinal);
        Assert.Contains("ShouldAllowNavigation", code, StringComparison.Ordinal);
    }

    [Fact]
    public void Texts_AreFriendlyAndUseDu()
    {
        Assert.Equal("Datenschutzerklärung in der App anzeigen", AppResources.NavPrivacyPolicyDescription);
        Assert.Contains("noch einmal", AppResources.DocumentViewerOfflineHint, StringComparison.Ordinal);
        Assert.Equal("Nochmal versuchen", AppResources.DocumentViewerRetryButton);
        Assert.Equal("https://zdlry.app/erinnerfant/datenschutz/", AppLinks.PrivacyPolicy.AbsoluteUri);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Erinnerfant.csproj")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }

    private sealed class RecordingDocumentViewer : IDocumentViewer
    {
        public Uri? Document { get; private set; }

        public string? Title { get; private set; }

        public Task<bool> ShowAsync(Uri document, string title)
        {
            Document = document;
            Title = title;
            return Task.FromResult(true);
        }
    }

    private sealed class RecordingNavigation : INavigationService
    {
        public string? PushedRoute { get; private set; }

        public IDictionary<string, object>? Parameters { get; private set; }

        public bool Throw { get; set; }

        public Task GoToAsync(string route) => Task.CompletedTask;

        public Task PushAsync(string route, IDictionary<string, object>? parameters = null)
        {
            if (Throw)
            {
                throw new InvalidOperationException("navigation failed");
            }

            PushedRoute = route;
            Parameters = parameters;
            return Task.CompletedTask;
        }

        public Task ReplaceAsync(string route, IDictionary<string, object>? parameters = null) => Task.CompletedTask;

        public Task GoBackAsync() => Task.CompletedTask;
    }
}
