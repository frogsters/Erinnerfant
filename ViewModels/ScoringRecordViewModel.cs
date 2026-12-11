using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.DataPool;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One recorded call, stay, trip or event on the scoring records page; tapping it excludes the record from the
/// evaluation or includes it again.
/// </summary>
public partial class ScoringRecordViewModel : ObservableObject
{
    private readonly Func<ScoringRecordViewModel, bool, Task> _setExcluded;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCounted), nameof(StateText), nameof(AccessibleName))]
    private bool isExcluded;

    /// <summary>
    /// Initializes a new instance of the <see cref="ScoringRecordViewModel"/> class.
    /// </summary>
    /// <param name="entry">The data pool entry of the record.</param>
    /// <param name="setExcluded">Stores the requested flag.</param>
    public ScoringRecordViewModel(DataPoolEntry entry, Func<ScoringRecordViewModel, bool, Task> setExcluded)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Entry = entry;
        _setExcluded = setExcluded;
        isExcluded = entry.IsExcludedFromScoring;

        var line = DiaryPresentation.CreateEntry(entry);
        Glyph = line.Glyph;
        Text = line.Text;
        Detail = line.Detail;
        TimeText = string.Format(CultureInfo.CurrentCulture, AppResources.ScoringRecordTimeFormat, entry.LocalTime);
    }

    /// <summary>Gets the data pool entry of the record.</summary>
    public DataPoolEntry Entry { get; }

    /// <summary>Gets the icon of the record kind.</summary>
    public string Glyph { get; }

    /// <summary>Gets the main text, as in the diary.</summary>
    public string Text { get; }

    /// <summary>Gets the detail line, as in the diary.</summary>
    public string Detail { get; }

    /// <summary>Gets whether <see cref="Detail"/> is shown.</summary>
    public bool HasDetail => !string.IsNullOrEmpty(Detail);

    /// <summary>Gets the local day and time of the record.</summary>
    public string TimeText { get; }

    /// <summary>Gets whether the record is a vehicle trip below the plausibility thresholds.</summary>
    public bool IsImplausible => Entry.IsImplausible;

    /// <summary>Gets whether the record is evaluated.</summary>
    public bool IsCounted => !IsExcluded && !IsImplausible;

    /// <summary>Gets the localized evaluation state.</summary>
    public string StateText => IsExcluded
        ? AppResources.ScoringStateExcluded
        : IsImplausible ? AppResources.ScoringStateImplausible : AppResources.ScoringStateCounted;

    /// <summary>Gets the text announced by screen readers.</summary>
    public string AccessibleName => string.Join(", ", new[] { TimeText, Text, Detail, StateText }.Where(p => !string.IsNullOrEmpty(p)));

    [RelayCommand]
    private Task ToggleAsync() => _setExcluded(this, !IsExcluded);
}
