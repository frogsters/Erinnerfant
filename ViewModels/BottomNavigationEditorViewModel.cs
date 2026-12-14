using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Services.Navigation;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin editor of the bottom navigation (issue #98): the chosen entries with up, down and remove buttons, the entries that
/// can still be added and a reset to the default. Start is fixed and not listed. Every change is saved at once and applies
/// to the bar without a restart.
/// </summary>
public sealed partial class BottomNavigationEditorViewModel : ViewModelBase
{
    private readonly IBottomNavigationService _navigation;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ResetCommand))]
    private bool isCustom;

    [ObservableProperty]
    private bool hasAddable;

    [ObservableProperty]
    private bool isFull;

    [ObservableProperty]
    private bool isEmpty;

    /// <summary>
    /// Initializes a new instance of the <see cref="BottomNavigationEditorViewModel"/> class.
    /// </summary>
    public BottomNavigationEditorViewModel(IBottomNavigationService navigation, ILogger<BottomNavigationEditorViewModel> logger)
        : base(logger)
    {
        _navigation = navigation;
        Load();
    }

    /// <summary>Gets the chosen entries from left to right, after the fixed start entry.</summary>
    public ObservableCollection<BottomNavigationItemViewModel> Chosen { get; } = new();

    /// <summary>Gets the entries that are not in the bar.</summary>
    public ObservableCollection<BottomNavigationItemViewModel> Addable { get; } = new();

    /// <summary>Reads the stored choice again.</summary>
    public void Load() => Show(_navigation.Current);

    /// <summary>Moves <paramref name="item"/> by <paramref name="offset"/> positions and saves the choice.</summary>
    public void Move(BottomNavigationItem item, int offset) =>
        Change(items => BottomNavigationMenu.Move(items, item, offset));

    /// <summary>Takes <paramref name="item"/> out of the bar and saves the choice.</summary>
    public void Remove(BottomNavigationItem item) =>
        Change(items => BottomNavigationMenu.Remove(items, item));

    /// <summary>Appends <paramref name="item"/> to the bar if there is room and saves the choice.</summary>
    public void Add(BottomNavigationItem item) =>
        Change(items => BottomNavigationMenu.Add(items, item));

    [RelayCommand(CanExecute = nameof(IsCustom))]
    private void Reset()
    {
        try
        {
            _navigation.Reset();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Resetting the bottom navigation failed");
        }

        Load();
    }

    private void Change(Func<IReadOnlyList<BottomNavigationItem>, IReadOnlyList<BottomNavigationItem>> change)
    {
        try
        {
            _navigation.Save(change(_navigation.Current));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Saving the bottom navigation failed");
        }

        Load();
    }

    private void Show(IReadOnlyList<BottomNavigationItem> items)
    {
        var canAdd = items.Count < BottomNavigationMenu.MaxItems;
        Chosen.Clear();
        for (var i = 0; i < items.Count; i++)
        {
            Chosen.Add(new BottomNavigationItemViewModel(items[i], i, items.Count, canAdd, Move, Remove, Add));
        }

        Addable.Clear();
        foreach (var item in BottomNavigationMenu.GetAddable(items))
        {
            Addable.Add(new BottomNavigationItemViewModel(item, -1, items.Count, canAdd, Move, Remove, Add));
        }

        HasAddable = Addable.Count > 0;
        IsFull = !canAdd;
        IsEmpty = items.Count == 0;
        IsCustom = !BottomNavigationMenu.IsDefault(items);
    }
}
