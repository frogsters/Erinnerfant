using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.DataPool;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public class ScoringRecordsViewModelTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    private readonly FakeDataPoolService _pool = new();
    private readonly FakeScoringExclusionService _exclusions = new();
    private readonly FakeAdminSession _session = new();
    private readonly ScoringRecordsViewModel _viewModel;

    public ScoringRecordsViewModelTests()
    {
        _viewModel = new ScoringRecordsViewModel(
            _pool,
            _exclusions,
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 11, 12, 0, 0, TimeSpan.Zero)),
            _session,
            NullLogger<ScoringRecordsViewModel>.Instance);
    }

    [Fact]
    public async Task Load_ShowsTheExcludableRecordsOfTheLastSevenDaysNewestFirst()
    {
        _pool.Add(DiaryEntries.Create(DataPoolSourceKind.Call, Today, "Mama", 9));
        _pool.Add(DiaryEntries.Create(DataPoolSourceKind.Event, Today.AddDays(-1), "Spaziergang", 15));
        _pool.Add(DiaryEntries.Create(DataPoolSourceKind.Appointment, Today, "Arzt", 10));

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(new DataPoolRange(Today.AddDays(-6), Today), Assert.Single(_pool.Ranges));
        Assert.Equal(new[] { "Mama", "Spaziergang" }, _viewModel.Records.Select(r => r.Entry.Title));
        Assert.False(_viewModel.IsEmpty);
    }

    [Fact]
    public async Task Load_MarksExcludedAndImplausibleRecords()
    {
        _pool.Add(DiaryEntries.Create(DataPoolSourceKind.Call, Today, "Mama", 9) with { IsExcludedFromScoring = true });
        _pool.Add(DiaryEntries.Create(DataPoolSourceKind.Place, Today, "Supermarkt", 10, isVehicleTrip: true) with { IsImplausible = true });
        _pool.Add(DiaryEntries.Create(DataPoolSourceKind.Event, Today, "Kaffee", 11));

        await _viewModel.LoadCommand.ExecuteAsync(null);

        var (coffee, trip, call) = (_viewModel.Records[0], _viewModel.Records[1], _viewModel.Records[2]);
        Assert.True(coffee.IsCounted);
        Assert.Equal(AppResources.ScoringStateCounted, coffee.StateText);
        Assert.False(trip.IsCounted);
        Assert.Equal(AppResources.ScoringStateImplausible, trip.StateText);
        Assert.False(call.IsCounted);
        Assert.Equal(AppResources.ScoringStateExcluded, call.StateText);
        Assert.Contains(AppResources.ScoringStateExcluded, call.AccessibleName);
    }

    [Fact]
    public async Task Toggle_ExcludesTheRecordAndIncludesItAgain()
    {
        _pool.Add(DiaryEntries.Create(DataPoolSourceKind.Call, Today, "Mama", 9));
        await _viewModel.LoadCommand.ExecuteAsync(null);
        var record = Assert.Single(_viewModel.Records);

        await record.ToggleCommand.ExecuteAsync(null);
        Assert.True(record.IsExcluded);
        Assert.False(record.IsCounted);

        await record.ToggleCommand.ExecuteAsync(null);
        Assert.False(record.IsExcluded);
        Assert.Equal(new[] { true, false }, _exclusions.Calls.Select(c => c.IsExcluded));
    }

    [Fact]
    public async Task Toggle_ShowsAnErrorWhenTheFlagCouldNotBeStored()
    {
        _pool.Add(DiaryEntries.Create(DataPoolSourceKind.Call, Today, "Mama", 9));
        await _viewModel.LoadCommand.ExecuteAsync(null);
        _exclusions.Succeeds = false;

        await _viewModel.Records[0].ToggleCommand.ExecuteAsync(null);

        Assert.False(_viewModel.Records[0].IsExcluded);
        Assert.Equal(AppResources.ErrorGeneric, _viewModel.ErrorMessage);
    }

    [Fact]
    public async Task NothingLoadsOrChangesWhileTheAdminTierIsLocked()
    {
        _pool.Add(DiaryEntries.Create(DataPoolSourceKind.Call, Today, "Mama", 9));
        await _viewModel.LoadCommand.ExecuteAsync(null);
        _session.IsAdminUnlocked = false;

        await _viewModel.Records[0].ToggleCommand.ExecuteAsync(null);
        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Empty(_exclusions.Calls);
        Assert.Single(_pool.Ranges);
    }

    [Fact]
    public async Task Load_ReportsAnEmptyList()
    {
        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.True(_viewModel.IsEmpty);
    }

    private sealed class FakeScoringExclusionService : IScoringExclusionService
    {
        public bool Succeeds { get; set; } = true;

        public List<(DataPoolEntry Entry, bool IsExcluded)> Calls { get; } = new();

        public bool CanExclude(DataPoolEntry entry) => entry.RecordKind is not null;

        public Task<bool> SetExcludedAsync(DataPoolEntry entry, bool isExcluded)
        {
            Calls.Add((entry, isExcluded));
            return Task.FromResult(Succeeds);
        }
    }
}
