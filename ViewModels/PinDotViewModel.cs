using CommunityToolkit.Mvvm.ComponentModel;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One position indicator of the PIN entry; digits themselves are never shown.
/// </summary>
public partial class PinDotViewModel : ObservableObject
{
    [ObservableProperty]
    private bool isFilled;
}
