using System.Xml.Linq;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Covers the setup assistant navigation: sticky step bar, sticky preview on step 3 and the fixed
/// Zurück/Weiter footer on every step (issue #143).
/// </summary>
public sealed class Issue143SetupNavigationTests
{
    private static readonly XNamespace Maui = "http://schemas.microsoft.com/dotnet/2021/maui";
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private static XDocument LoadSetupPage() => XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/SetupPage.xaml"));

    private static XElement Named(XDocument doc, string name) =>
        doc.Descendants().Single(e => (string?)e.Attribute(X + "Name") == name);

    private static bool IsInside(XElement element, XElement ancestor) => element.Ancestors().Contains(ancestor);

    [Fact]
    public void StepBarAndTitle_StayOutsideTheScrollView()
    {
        var doc = LoadSetupPage();
        var header = Named(doc, "StickyHeader");
        var scroll = Named(doc, "StepScroll");

        Assert.Equal("0", (string?)header.Attribute("Grid.Row"));
        Assert.Equal("1", (string?)scroll.Attribute("Grid.Row"));
        Assert.False(IsInside(header, scroll));

        var progress = header.Descendants(Maui + "ProgressBar").Single();
        Assert.Equal("{Binding StepProgress}", (string?)progress.Attribute("Progress"));
        Assert.Contains(header.Descendants(Maui + "Label"), l => (string?)l.Attribute("Text") == "{Binding StepTitle}");
    }

    [Fact]
    public void Step3Preview_IsStickyAtTheTopOfTheHeader()
    {
        var doc = LoadSetupPage();
        var header = Named(doc, "StickyHeader");
        var scroll = Named(doc, "StepScroll");

        var preview = header.Elements().Last();
        Assert.Equal("Border", preview.Name.LocalName);
        Assert.Equal("{Binding IsCapabilitiesStep}", (string?)preview.Attribute("IsVisible"));
        Assert.Contains(preview.Descendants(Maui + "Label"), l => (string?)l.Attribute("Text") == "{Binding PreviewSummaryText}");
        Assert.DoesNotContain(scroll.Descendants(), e => (string?)e.Attribute("Text") == "{Binding PreviewSummaryText}");
        Assert.Empty(preview.Descendants(Maui + "Button"));
    }

    [Fact]
    public void Footer_ShowsBackAndNextSideBySide_OutsideTheScrollView()
    {
        var doc = LoadSetupPage();
        var footer = Named(doc, "NavigationFooter");
        var scroll = Named(doc, "StepScroll");

        Assert.Equal("2", (string?)footer.Attribute("Grid.Row"));
        Assert.Equal("*,*", (string?)footer.Attribute("ColumnDefinitions"));
        Assert.False(IsInside(footer, scroll));

        var buttons = footer.Elements(Maui + "Button").ToList();
        Assert.Equal(2, buttons.Count);
        Assert.Equal("0", (string?)buttons[0].Attribute("Grid.Column"));
        Assert.Equal("{Binding BackCommand}", (string?)buttons[0].Attribute("Command"));
        Assert.Equal("{Binding CanGoBack}", (string?)buttons[0].Attribute("IsVisible"));
        Assert.Equal("1", (string?)buttons[1].Attribute("Grid.Column"));
        Assert.Equal("{Binding NextCommand}", (string?)buttons[1].Attribute("Command"));
        Assert.Null(buttons[1].Attribute("IsVisible"));
    }

    [Fact]
    public void FitsAndCustomizeButtons_AreGone_AndTheEndShowsTheSettingsHint()
    {
        var doc = LoadSetupPage();
        var texts = doc.Descendants().Attributes("Text").Select(a => a.Value).ToList();

        Assert.DoesNotContain(texts, t => t.Contains("SetupPreviewFitsButton", StringComparison.Ordinal));
        Assert.DoesNotContain(texts, t => t.Contains("SetupPreviewCustomizeButton", StringComparison.Ordinal));
        Assert.DoesNotContain(texts, t => t.Contains("CapabilitiesAcceptButtonText", StringComparison.Ordinal));

        var hint = doc.Descendants(Maui + "Label").Single(l => ((string?)l.Attribute("Text"))?.Contains("SetupCustomizeLaterHint", StringComparison.Ordinal) == true);
        var permissionsPanel = Named(doc, "PermissionsStepPanel");
        Assert.True(IsInside(hint, permissionsPanel));
        Assert.Contains("Betreuer-Bereich", AppResources.SetupCustomizeLaterHint, StringComparison.Ordinal);
        Assert.Contains("Einstellungen", AppResources.SetupCustomizeLaterHint, StringComparison.Ordinal);
    }

    [Fact]
    public void SkipButtons_StayInsideTheOptionalSteps()
    {
        var doc = LoadSetupPage();
        var skips = doc.Descendants(Maui + "Button")
            .Where(b => (string?)b.Attribute("Command") == "{Binding SkipStepCommand}")
            .ToList();

        Assert.Equal(2, skips.Count);
        Assert.Contains(skips, b => IsInside(b, Named(doc, "EmergencyStepPanel")));
        Assert.Contains(skips, b => IsInside(b, Named(doc, "AdminPinStepPanel")));
        Assert.All(skips, b => Assert.False(IsInside(b, Named(doc, "NavigationFooter"))));
    }

    [Fact]
    public async Task NextButtonText_IsAlwaysWeiter_UntilTheLastStep()
    {
        var setup = CreateSetup();

        for (var step = 1; step < SetupViewModel.StepCount; step++)
        {
            Assert.Equal(step, setup.CurrentStep);
            Assert.Equal(AppResources.SetupContinueButton, setup.NextButtonText);
            setup.UserName = "Maria";
            setup.BirthDate = new DateTime(1948, 3, 1);
            await setup.NextCommand.ExecuteAsync(null);
        }

        Assert.True(setup.IsPermissionsStep);
        Assert.Equal(AppResources.SetupStartAppButton, setup.NextButtonText);
    }

    [Fact]
    public async Task NextOnStep3_AdvancesToTheHomeScreenStep()
    {
        var setup = CreateSetup();
        await setup.NextCommand.ExecuteAsync(null);
        setup.UserName = "Maria";
        setup.BirthDate = new DateTime(1948, 3, 1);
        await setup.NextCommand.ExecuteAsync(null);
        Assert.True(setup.IsCapabilitiesStep);

        await setup.NextCommand.ExecuteAsync(null);

        Assert.True(setup.IsHomeScreenStep);
        Assert.True(setup.CanGoBack);
    }

    private SetupViewModel CreateSetup() => new(
        _db.People,
        new FakeSettingsService(),
        new FakeKioskService(),
        new FakeNavigation(),
        new ManualTimeProvider(new DateTimeOffset(2026, 12, 18, 10, 0, 0, TimeSpan.Zero)),
        NullLogger<SetupViewModel>.Instance,
        new CapabilityProfileMapper());

    private readonly TestDatabase _db = new();
}
