using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Lists;
using Erinnerfant.Services.Speech;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Issue #107: entries of an active list can be edited and deleted from their action sheet; a tap still checks them off.
/// </summary>
public sealed class ListDetailViewModelTests : IAsyncLifetime
{
    private readonly TestDatabase _db = new();
    private readonly FeatureFlagService _features;
    private readonly ListService _service;
    private readonly FakeDialogService _dialogs = new();
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 18, 10, 0, 0, TimeSpan.Zero));

    public ListDetailViewModelTests()
    {
        _features = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
        _service = new ListService(
            _db.Lists,
            _db.Database,
            _db.People,
            _features,
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.Zero)),
            NullLogger<ListService>.Instance);
    }

    public Task InitializeAsync() => _features.InitializeAsync();

    public async Task DisposeAsync()
    {
        _features.Dispose();
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task ActiveList_OffersEditAndDelete()
    {
        var (vm, item) = await LoadWithEntryAsync("Milch");

        item.OpenMenuCommand.Execute(null);

        Assert.True(vm.Menus.IsOpen);
        Assert.Equal("Milch", vm.Menus.Title);
        Assert.Equal(
            new[] { AppResources.ListItemMenuEdit, AppResources.ListItemMenuDelete },
            vm.Menus.Actions.Select(a => a.Title));
    }

    [Fact]
    public async Task FinishedList_OffersNoActions()
    {
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        await _service.AddItemAsync(list.Id, "Milch");
        await _service.ArchiveListAsync(list.Id);

        var vm = await LoadAsync(list.Id);

        Assert.False(Assert.Single(vm.Items).HasMenu);
    }

    [Fact]
    public async Task Tap_StillChecksTheEntryOff()
    {
        var (vm, item) = await LoadWithEntryAsync("Milch");

        await item.ToggleCommand.ExecuteAsync(null);

        Assert.True(item.IsChecked);
        Assert.False(vm.Menus.IsOpen);
    }

    [Fact]
    public async Task Edit_PromptsWithTheCurrentText_AndSavesTheTrimmedNewOne()
    {
        var (vm, item) = await LoadWithEntryAsync("Milch");
        _dialogs.PromptResult = "  Hafermilch ";

        await RunActionAsync(vm, item, AppResources.ListItemMenuEdit);

        Assert.Equal("Milch", _dialogs.LastPrompt?.InitialValue);
        Assert.Equal("Hafermilch", item.Text);
        Assert.Equal("Hafermilch", (await _db.Lists.GetItemAsync(item.Id))!.Text);
        Assert.False(vm.Menus.IsOpen);
    }

    [Fact]
    public async Task Edit_Cancelled_KeepsTheEntry()
    {
        var (vm, item) = await LoadWithEntryAsync("Milch");
        _dialogs.PromptResult = null;

        await RunActionAsync(vm, item, AppResources.ListItemMenuEdit);

        Assert.Equal("Milch", item.Text);
        Assert.Equal("Milch", (await _db.Lists.GetItemAsync(item.Id))!.Text);
    }

    [Fact]
    public async Task Edit_WithBlankText_AsksForText_AndKeepsTheEntry()
    {
        var (vm, item) = await LoadWithEntryAsync("Milch");
        _dialogs.PromptResult = "   ";

        await RunActionAsync(vm, item, AppResources.ListItemMenuEdit);

        Assert.Equal(AppResources.ListDetailTextRequired, vm.StatusMessage);
        Assert.Equal("Milch", (await _db.Lists.GetItemAsync(item.Id))!.Text);
    }

    [Fact]
    public async Task Delete_AfterConfirmation_RemovesTheEntry()
    {
        var (vm, item) = await LoadWithEntryAsync("Milch");

        await RunActionAsync(vm, item, AppResources.ListItemMenuDelete);

        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, AppResources.ListItemDeleteMessageFormat, "Milch"),
            _dialogs.LastConfirm?.Message);
        Assert.Empty(vm.Items);
        Assert.True(vm.HasNoItems);
        Assert.Null(await _db.Lists.GetItemAsync(item.Id));
    }

    [Fact]
    public async Task Delete_Declined_KeepsTheEntry()
    {
        var (vm, item) = await LoadWithEntryAsync("Milch");
        _dialogs.ConfirmResult = false;

        await RunActionAsync(vm, item, AppResources.ListItemMenuDelete);

        Assert.Single(vm.Items);
        Assert.NotNull(await _db.Lists.GetItemAsync(item.Id));
    }

    private async Task<(ListDetailViewModel Vm, ListItemViewModel Item)> LoadWithEntryAsync(string text)
    {
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        await _service.AddItemAsync(list.Id, text);
        var vm = await LoadAsync(list.Id);
        return (vm, Assert.Single(vm.Items));
    }

    private async Task<ListDetailViewModel> LoadAsync(Guid listId)
    {
        var vm = new ListDetailViewModel(
            _service,
            new VoiceInputViewModel(new SpeechToTextStub(), new FakeFeatureFlagService()),
            new FakeNavigation(),
            _dialogs,
            new InlineUiDispatcher(),
            _time,
            NullLogger<ListDetailViewModel>.Instance);
        vm.Initialize(listId);
        await vm.LoadCommand.ExecuteAsync(null);
        Assert.Null(vm.ErrorMessage);
        return vm;
    }

    private static async Task RunActionAsync(ListDetailViewModel vm, ListItemViewModel item, string title)
    {
        item.OpenMenuCommand.Execute(null);
        var command = (IAsyncRelayCommand)vm.Menus.Actions.Single(a => a.Title == title).Command;
        await command.ExecuteAsync(null);
        Assert.Null(vm.ErrorMessage);
    }

    private sealed class SpeechToTextStub : ISpeechToTextService
    {
        public Task<bool> RequestPermissionsAsync(CancellationToken cancellationToken = default) => Task.FromResult(false);

        public Task<SpeechRecognitionResult> ListenAsync(CultureInfo culture, IProgress<string>? partialResult = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
