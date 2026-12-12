using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Diary;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One filter chip of the diary page, e.g. "Telefonate".
/// </summary>
public sealed partial class DiaryFilterChipViewModel : ObservableObject
{
    private readonly Func<DiaryFilter, Task> _select;

    [ObservableProperty]
    private bool isSelected;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiaryFilterChipViewModel"/> class.
    /// </summary>
    public DiaryFilterChipViewModel(DiaryFilter filter, Func<DiaryFilter, Task> select)
    {
        Filter = filter;
        _select = select;
    }

    /// <summary>Gets the filter of the chip.</summary>
    public DiaryFilter Filter { get; }

    /// <summary>Gets the localized label.</summary>
    public string Label => GetLabel(Filter);

    /// <summary>Gets the localized label of <paramref name="filter"/>.</summary>
    public static string GetLabel(DiaryFilter filter) => filter switch
    {
        DiaryFilter.Calls => AppResources.DiaryFilterCalls,
        DiaryFilter.Trips => AppResources.DiaryFilterTrips,
        DiaryFilter.Notes => AppResources.DiaryFilterNotes,
        DiaryFilter.Photos => AppResources.DiaryFilterPhotos,
        _ => AppResources.DiaryFilterAll
    };

    /// <summary>Shows the diary with this filter.</summary>
    [RelayCommand]
    private Task SelectAsync() => _select(Filter);
}
