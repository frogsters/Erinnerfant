using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Lists;
using Erinnerfant.Services.Navigation;
using Erinnerfant.Services.Speech;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Issue #158: on the list page a swipe to the right checks an entry off or on, a swipe to the left deletes it and offers
/// "Rückgängig" for 7 seconds.
/// </summary>
public sealed class Issue158ListSwipeTests : IAsyncLifetime
{
    private readonly TestDatabase _db = new();
    private readonly FeatureFlagService _features;
    private readonly ListService _service;
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 18, 10, 0, 0, TimeSpan.Zero));

    public Issue158ListSwipeTests()
    {
        _features = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
        _service = new ListService(_db.Lists, _db.Database, _db.People, _features, _time, NullLogger<ListService>.Instance);
    }

    public Task InitializeAsync() => _features.InitializeAsync();

    public Task DisposeAsync()
    {
        _features.Dispose();
        return _db.DisposeAsync().AsTask();
    }

    [Fact]
    public async Task SwipeRight_ChecksTheEntryOffAndOnAgain()
    {
        var (vm, _) = await LoadAsync("Milch", "Brot");
        var milk = vm.Items[0];

        await milk.SwipeRightCommand.ExecuteAsync(null);
        Assert.True(milk.IsChecked);
        Assert.Equal(AppResources.ListItemSwipeUncheck, milk.SwipeRightCue);

        await milk.SwipeRightCommand.ExecuteAsync(null);
        Assert.False(milk.IsChecked);
        Assert.Equal(AppResources.ListItemSwipeCheck, milk.SwipeRightCue);
        Assert.Equal(2, vm.Items.Count);
    }

    [Fact]
    public async Task SwipeLeft_DeletesWithoutAskingAndUndoRestoresItInPlace()
    {
        var (vm, listId) = await LoadAsync("Milch", "Brot", "Eier");
        var bread = vm.Items[1];
        await bread.ToggleCommand.ExecuteAsync(null);

        await bread.SwipeLeftCommand.ExecuteAsync(null);

        Assert.Equal(["Milch", "Eier"], vm.Items.Select(i => i.Text));
        Assert.Null(await _db.Lists.GetItemAsync(bread.Id));
        Assert.True(vm.IsUndoVisible);
        Assert.Equal(string.Format(AppResources.ListItemUndoDeletedFormat, "Brot"), vm.UndoText);
        Assert.Null(await _db.Database.GetEventBySourceReferenceAsync(EventSource.List, bread.Id));

        await vm.UndoDeleteCommand.ExecuteAsync(null);

        Assert.Equal(["Milch", "Brot", "Eier"], vm.Items.Select(i => i.Text));
        Assert.True(vm.Items[1].IsChecked);
        Assert.False(vm.IsUndoVisible);
        Assert.NotNull(await _db.Database.GetEventBySourceReferenceAsync(EventSource.List, bread.Id));
        Assert.Equal(3, (await _db.Lists.GetItemsAsync(listId)).Count);
    }

    [Fact]
    public async Task Undo_DisappearsAfterSevenSeconds()
    {
        var (vm, _) = await LoadAsync("Milch");

        await vm.Items[0].SwipeLeftCommand.ExecuteAsync(null);
        _time.Advance(TimeSpan.FromSeconds(6));
        Assert.True(vm.IsUndoVisible);

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.False(vm.IsUndoVisible);
        Assert.Empty(vm.Items);
    }

    [Fact]
    public async Task FinishedList_OffersOnlyTheSwipeToTheRight()
    {
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        await _service.AddItemAsync(list.Id, "Milch");
        await _service.ArchiveListAsync(list.Id);
        var vm = await LoadPageAsync(list.Id);

        Assert.Equal(HorizontalSwipeDirections.Right, Assert.Single(vm.Items).SwipeDirections);
    }

    [Fact]
    public void Drag_ListEntry_CommitsBothDirectionsAfter96Dp()
    {
        var both = HorizontalSwipeDirections.Left | HorizontalSwipeDirections.Right;

        var left = new TaskSwipeDrag();
        left.Press(300, 100, 300);
        left.Move(180, 102, both);
        Assert.Equal(-120, left.Offset);
        Assert.Equal(TaskSwipeAction.Dismiss, left.Release(both));

        var right = new TaskSwipeDrag();
        right.Press(300, 100, 300);
        right.Move(420, 98, both);
        Assert.Equal(TaskSwipeAction.Later, right.Release(both));

        var fromEdge = new TaskSwipeDrag();
        fromEdge.Press(10, 100, 10);
        fromEdge.Move(200, 100, both);
        Assert.False(fromEdge.IsDragging);
    }

    private async Task<(ListDetailViewModel Vm, Guid ListId)> LoadAsync(params string[] entries)
    {
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        foreach (var entry in entries)
        {
            await _service.AddItemAsync(list.Id, entry);
        }

        return (await LoadPageAsync(list.Id), list.Id);
    }

    private async Task<ListDetailViewModel> LoadPageAsync(Guid listId)
    {
        var vm = new ListDetailViewModel(
            _service,
            new VoiceInputViewModel(new SpeechToTextStub(), new FakeFeatureFlagService()),
            new FakeNavigation(),
            new FakeDialogService(),
            new InlineUiDispatcher(),
            _time,
            NullLogger<ListDetailViewModel>.Instance);
        vm.Initialize(listId);
        await vm.LoadCommand.ExecuteAsync(null);
        Assert.Null(vm.ErrorMessage);
        return vm;
    }

    private sealed class SpeechToTextStub : ISpeechToTextService
    {
        public Task<bool> RequestPermissionsAsync(CancellationToken cancellationToken = default) => Task.FromResult(false);

        public Task<SpeechRecognitionResult> ListenAsync(CultureInfo culture, IProgress<string>? partialResult = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
