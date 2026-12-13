using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin editor of the order of the start page sections (issue #72): up and down buttons per section and a reset to the
/// default; every change is saved at once and shows when the start page appears again.
/// </summary>
public sealed partial class DashboardSectionOrderEditorViewModel : ViewModelBase
{
    private readonly IDashboardSectionOrderService _order;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ResetCommand))]
    private bool isCustom;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardSectionOrderEditorViewModel"/> class.
    /// </summary>
    public DashboardSectionOrderEditorViewModel(IDashboardSectionOrderService order, ILogger<DashboardSectionOrderEditorViewModel> logger)
        : base(logger)
    {
        _order = order;
        Load();
    }

    /// <summary>Gets the sections in their current order.</summary>
    public ObservableCollection<DashboardSectionOrderItemViewModel> Items { get; } = new();

    /// <summary>Reads the stored order again.</summary>
    public void Load() => Show(_order.Current);

    /// <summary>Moves <paramref name="section"/> by <paramref name="offset"/> positions and saves the order.</summary>
    public void Move(DashboardSection section, int offset)
    {
        try
        {
            _order.Save(DashboardSectionOrder.Move(_order.Current, section, offset));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Saving the start page section order failed");
        }

        Show(_order.Current);
    }

    [RelayCommand(CanExecute = nameof(IsCustom))]
    private void Reset()
    {
        try
        {
            _order.Reset();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Resetting the start page section order failed");
        }

        Show(_order.Current);
    }

    private void Show(IReadOnlyList<DashboardSection> order)
    {
        Items.Clear();
        for (var i = 0; i < order.Count; i++)
        {
            Items.Add(new DashboardSectionOrderItemViewModel(order[i], i, order.Count, Move));
        }

        IsCustom = !DashboardSectionOrder.IsDefault(order);
    }
}
