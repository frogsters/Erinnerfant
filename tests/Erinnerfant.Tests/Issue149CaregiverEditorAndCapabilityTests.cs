using System.Xml.Linq;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.HomeWidgets;
using Erinnerfant.Services.HomeWidgets.Providers;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Erinnerfant.ViewModels.HomeWidgets;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Erinnerfant.Tests;

public sealed class Issue149CaregiverEditorAndCapabilityTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SetupViewModel_CapabilityChange_AsksWhetherToResetStartPageLayout(bool confirmReset)
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"erinnerfant-cap-{Guid.NewGuid():N}.db3");
        try
        {
            await using var provider = new SqliteConnectionProvider(
                new DatabaseOptions(dbPath),
                NullLogger<SqliteConnectionProvider>.Instance);
            var repo = new HomeWidgetLayoutRepository(provider);

            // Seed a custom layout containing a kiosk icon widget.
            var customIcon = new HomeWidgetInstance
            {
                TypeKey = HomeWidgetTypes.IconApp,
                Position = 0,
                Size = HomeWidgetSize.Small,
                ConfigJson = HomeWidgetConfigSerializer.Serialize(new IconWidgetConfig { TargetAppKey = "clock" })
            };
            await repo.ReplaceAllAsync([customIcon]);

            var dialog = new RecordingDialogService(confirmReset);
            var settings = new FakeSettingsService();
            var nav = new FakeNavigation();
            var people = new PersonRepository(provider);
            var kiosk = new FakeKioskService();
            var capStore = new InMemoryCapabilityStore(new CapabilityProfile(Memory: CapabilityLevel.SomeSupport, PhoneExperience: CapabilityLevel.SomeSupport));

            var vm = new SetupViewModel(
                people,
                settings,
                kiosk,
                nav,
                TimeProvider.System,
                NullLogger<SetupViewModel>.Instance,
                capabilityStore: capStore,
                widgetLayout: repo,
                dialogs: dialog);

            vm.IsCapabilityOnlyMode = true;
            // Switch Memory to StrongSupport
            vm.CapabilityAreas[3].Select(CapabilityLevel.StrongSupport);
            await vm.AcceptCapabilitiesCommand.ExecuteAsync(null);

            Assert.Equal(AppResources.CapabilityResetHomeTitle, dialog.LastTitle);
            Assert.Equal(AppResources.CapabilityResetHomeMessage, dialog.LastMessage);
            Assert.Equal(AppResources.CapabilityResetHomeConfirm, dialog.LastAccept);
            Assert.Equal(AppResources.CapabilityResetHomeKeep, dialog.LastCancel);

            var after = await repo.GetAllAsync();
            if (confirmReset)
            {
                Assert.DoesNotContain(after, w => w.TypeKey == HomeWidgetTypes.IconApp);
                Assert.Contains(after, w => w.TypeKey == HomeWidgetTypes.ContactsFavorites && w.Size == HomeWidgetSize.Wide);
            }
            else
            {
                Assert.Single(after);
                Assert.Equal(HomeWidgetTypes.IconApp, after[0].TypeKey);
            }
        }
        finally
        {
            if (File.Exists(dbPath))
            {
                File.Delete(dbPath);
            }
        }
    }

    [Fact]
    public void DashboardWidgetSettingsPageXaml_RespectsXamlRules()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Erinnerfant.csproj")))
        {
            dir = dir.Parent;
        }

        var path = Path.Combine(dir!.FullName, "Views", "DashboardWidgetSettingsPage.xaml");
        var doc = XDocument.Load(path);
        var elements = doc.Descendants().ToList();

        Assert.DoesNotContain(elements, e => e.Name.LocalName == "FlexLayout");
        Assert.DoesNotContain(elements, e => e.Name.LocalName == "ContentPresenter");
        Assert.DoesNotContain(elements, e =>
            e.Attribute("BindingContext") is not null && e.Attribute("IsVisible") is not null);
    }

    [Fact]
    public void EditorItem_HidesSizePickerForSingleSizeWidgets_AndShowsOnlyAllowedSizes()
    {
        var singleDesc = new HomeWidgetDescriptor(
            HomeWidgetTypes.ContactsFavorites,
            HomeWidgetCategory.PhoneAndContacts,
            "Favoriten-Kontakte",
            "Beschreibung",
            "icon",
            [HomeWidgetSize.Wide],
            HomeWidgetSize.Wide,
            IsConfigurable: true);

        // Even if an older stored row still has Large, EffectiveSize normalizes to Wide.
        var singleInstance = new HomeWidgetInstance
        {
            TypeKey = HomeWidgetTypes.ContactsFavorites,
            Size = HomeWidgetSize.Large
        };

        var singleItem = new HomeWidgetEditorItemViewModel(
            singleInstance,
            singleDesc,
            0,
            2,
            (_, _) => Task.CompletedTask,
            (_, _) => Task.CompletedTask,
            (_, _) => Task.CompletedTask,
            _ => Task.CompletedTask,
            _ => Task.CompletedTask);

        Assert.False(singleItem.ShowSizePicker);
        Assert.Equal(HomeWidgetSize.Wide, singleItem.EffectiveSize);
        Assert.True(singleItem.IsWideSelected);
        Assert.False(singleItem.SupportsSmall);
        Assert.False(singleItem.SupportsLarge);
        Assert.Contains(AppResources.HomeWidgetSettingsConfigureButton, singleItem.ConfigureDescription, StringComparison.Ordinal);

        var tallDesc = new HomeWidgetDescriptor(
            HomeWidgetTypes.TasksOpen,
            HomeWidgetCategory.Tasks,
            "Offene Aufgaben",
            "Beschreibung",
            "icon",
            [HomeWidgetSize.Wide, HomeWidgetSize.Large],
            HomeWidgetSize.Wide);

        HomeWidgetSize? selected = null;
        var tallItem = new HomeWidgetEditorItemViewModel(
            new HomeWidgetInstance { TypeKey = HomeWidgetTypes.TasksOpen, Size = HomeWidgetSize.Wide },
            tallDesc,
            1,
            2,
            (_, _) => Task.CompletedTask,
            (_, s) =>
            {
                selected = s;
                return Task.CompletedTask;
            },
            (_, _) => Task.CompletedTask,
            _ => Task.CompletedTask,
            _ => Task.CompletedTask);

        Assert.True(tallItem.ShowSizePicker);
        Assert.False(tallItem.SupportsSmall);
        Assert.True(tallItem.SupportsWide);
        Assert.True(tallItem.SupportsLarge);
        Assert.True(tallItem.IsWideSelected);
        Assert.False(tallItem.IsLargeSelected);

        tallItem.SelectLargeCommand.Execute(null);
        Assert.Equal(HomeWidgetSize.Large, selected);
    }

    [Fact]
    public void PreviewRow_ExposesMutuallyExclusiveTrueToShapeFlags()
    {
        var wideRow = new HomeWidgetPreviewRow(new HomeWidgetPreviewItem("g", "Termine", HomeWidgetSize.Wide));
        Assert.True(wideRow.IsSingleWide);
        Assert.False(wideRow.IsSingleTall);
        Assert.False(wideRow.IsLoneSmall);
        Assert.False(wideRow.IsPaired);

        var tallRow = new HomeWidgetPreviewRow(new HomeWidgetPreviewItem("g", "Aufgaben", HomeWidgetSize.Large));
        Assert.True(tallRow.IsSingleTall);
        Assert.False(tallRow.IsSingleWide);
        Assert.False(tallRow.IsLoneSmall);
        Assert.False(tallRow.IsPaired);

        var loneSmallRow = new HomeWidgetPreviewRow(new HomeWidgetPreviewItem("g", "Uhr", HomeWidgetSize.Small));
        Assert.True(loneSmallRow.IsLoneSmall);
        Assert.False(loneSmallRow.IsSingleWide);
        Assert.False(loneSmallRow.IsSingleTall);
        Assert.False(loneSmallRow.IsPaired);

        var pairedRow = new HomeWidgetPreviewRow(
            new HomeWidgetPreviewItem("g1", "Uhr", HomeWidgetSize.Small),
            new HomeWidgetPreviewItem("g2", "Wetter", HomeWidgetSize.Small));
        Assert.True(pairedRow.IsPaired);
        Assert.False(pairedRow.IsLoneSmall);
        Assert.False(pairedRow.IsSingleWide);
        Assert.False(pairedRow.IsSingleTall);
    }

    [Fact]
    public void DashboardWidgetSettingsPageXaml_UsesUniform56DpRoundIconButtons_VisualSizePicker_AndNoSwipe()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Erinnerfant.csproj")))
        {
            dir = dir.Parent;
        }

        var path = Path.Combine(dir!.FullName, "Views", "DashboardWidgetSettingsPage.xaml");
        var text = File.ReadAllText(path);
        var doc = XDocument.Load(path);
        var elements = doc.Descendants().ToList();

        // No swipe deletion in the caregiver editor (issue #159).
        Assert.DoesNotContain(elements, e => e.Name.LocalName is "SwipeGestureRecognizer" or "SwipeView");

        // Uniform 56 dp round icon buttons for gear, up, down, trash.
        Assert.Contains("Style=\"{StaticResource EditorRoundIconButton}\"", text, StringComparison.Ordinal);
        Assert.Contains("Icons.Settings", text, StringComparison.Ordinal);
        Assert.Contains("ConfigureDescription", text, StringComparison.Ordinal);

        // Visual size picker replaces the old cycling text button.
        Assert.Contains("ShowSizePicker", text, StringComparison.Ordinal);
        Assert.DoesNotContain("CycleSizeCommand", text, StringComparison.Ordinal);
    }

    [Fact]
    public void MainPageXaml_PlacesBottomHomeWidgetsInsidePaddedPageLayout_AndUsesUnifiedCardFrame()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Erinnerfant.csproj")))
        {
            dir = dir.Parent;
        }

        var mainPath = Path.Combine(dir!.FullName, "Views", "MainPage.xaml");
        var mainDoc = XDocument.Load(mainPath);
        XNamespace x = "http://schemas.microsoft.com/winfx/2009/xaml";

        var bottomWidgets = mainDoc.Descendants().First(e => (string?)e.Attribute(x + "Name") == "BottomHomeWidgets");
        var parentStack = bottomWidgets.Parent;
        Assert.NotNull(parentStack);
        Assert.Equal("VerticalStackLayout", parentStack!.Name.LocalName);
        Assert.Equal("{StaticResource PageLayout}", (string?)parentStack.Attribute("Style"));

        var hostText = File.ReadAllText(Path.Combine(dir.FullName, "Controls", "HomeWidgetHost.xaml"));
        Assert.Contains("Style=\"{StaticResource HomeWidgetCardBorder}\"", hostText, StringComparison.Ordinal);
        Assert.DoesNotContain("Style=\"{StaticResource CardBorder}\"", hostText, StringComparison.Ordinal);
    }

    private sealed class RecordingDialogService : IDialogService
    {
        private readonly bool _result;
        public RecordingDialogService(bool result) => _result = result;
        public string? LastTitle { get; private set; }
        public string? LastMessage { get; private set; }
        public string? LastAccept { get; private set; }
        public string? LastCancel { get; private set; }

        public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel)
        {
            LastTitle = title;
            LastMessage = message;
            LastAccept = accept;
            LastCancel = cancel;
            return Task.FromResult(_result);
        }

        public Task AlertAsync(string title, string message, string cancel) => Task.CompletedTask;
        public Task<string?> PromptAsync(string title, string message, string accept, string cancel, string? initialValue = null) => Task.FromResult<string?>(null);
        public Task<string?> ChooseAsync(string title, string cancel, IReadOnlyList<string> options) => Task.FromResult<string?>(null);
    }

    private sealed class InMemoryCapabilityStore : ICapabilityProfileStore
    {
        public InMemoryCapabilityStore(CapabilityProfile initial) => Current = initial;
        public CapabilityProfile Current { get; private set; }
        public bool HasSavedProfile => true;
        public void Save(CapabilityProfile profile) => Current = profile;
    }
}
