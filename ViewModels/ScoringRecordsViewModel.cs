using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin list of the records of the last days (calls, stays, trips and logged events) where single records can be
/// excluded from scoring and proactive evaluation, or included again (soft exclude, issue #22).
/// </summary>
public partial class ScoringRecordsViewModel : AdminViewModelBase
{
    /// <summary>The number of days shown, today included.</summary>
    public const int ShownDays = 7;

    private static readonly DataPoolSourceKind[] Sources =
        [DataPoolSourceKind.Call, DataPoolSourceKind.Place, DataPoolSourceKind.Event];

    private readonly IDataPoolService _dataPool;
    private readonly IScoringExclusionService _exclusions;
    private readonly TimeProvider _time;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool isLoaded;

    /// <summary>
    /// Initializes a new instance of the <see cref="ScoringRecordsViewModel"/> class.
    /// </summary>
    public ScoringRecordsViewModel(
        IDataPoolService dataPool,
        IScoringExclusionService exclusions,
        TimeProvider time,
        IAdminSessionService adminSession,
        ILogger<ScoringRecordsViewModel> logger)
        : base(adminSession, logger)
    {
        _dataPool = dataPool;
        _exclusions = exclusions;
        _time = time;
        Records.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IsEmpty));
    }

    /// <summary>Gets the records, newest first.</summary>
    public ObservableCollection<ScoringRecordViewModel> Records { get; } = new();

    /// <summary>Gets whether the loaded list is empty.</summary>
    public bool IsEmpty => IsLoaded && Records.Count == 0;

    /// <summary>Loads the records of the last <see cref="ShownDays"/> days.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAdminAsync(async () =>
    {
        var today = DateOnly.FromDateTime(_time.GetLocalNow().DateTime);
        var result = await _dataPool.GetEntriesAsync(new DataPoolRange(today.AddDays(1 - ShownDays), today), Sources);

        Records.Clear();
        foreach (var entry in result.Entries.Where(_exclusions.CanExclude).OrderByDescending(e => e.LocalTime))
        {
            Records.Add(new ScoringRecordViewModel(entry, SetExcludedAsync));
        }

        IsLoaded = true;
    });

    private Task SetExcludedAsync(ScoringRecordViewModel record, bool isExcluded) => RunAdminAsync(async () =>
    {
        if (await _exclusions.SetExcludedAsync(record.Entry, isExcluded))
        {
            record.IsExcluded = isExcluded;
            return;
        }

        ErrorMessage = AppResources.ErrorGeneric;
    });
}
