using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Services.Phone;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// A warm recommendation to make Erinnerfant the default phone app (issue #155), shown where call features depend on
/// <c>ROLE_DIALER</c>: the central permissions page, the diary filter "Telefonate" and the tasks. It uses the existing
/// role request of <see cref="IDefaultDialerService"/>.
/// </summary>
public partial class DefaultDialerHintViewModel : ViewModelBase
{
    private readonly IDefaultDialerService _dialer;

    [ObservableProperty]
    private bool isVisible;

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultDialerHintViewModel"/> class.
    /// </summary>
    public DefaultDialerHintViewModel(IDefaultDialerService dialer, ILogger<DefaultDialerHintViewModel> logger)
        : base(logger)
    {
        _dialer = dialer;
        Refresh();
    }

    /// <summary>Shows the hint while the platform supports the role and Erinnerfant does not hold it.</summary>
    public void Refresh()
    {
        try
        {
            IsVisible = _dialer.IsSupported && !_dialer.IsDefaultDialer;
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Reading the default phone app role failed");
            IsVisible = false;
        }
    }

    /// <summary>Asks the system to make Erinnerfant the default phone app.</summary>
    [RelayCommand]
    private Task RequestAsync() => RunSafeAsync(async () =>
    {
        await _dialer.RequestDefaultDialerAsync();
        Refresh();
    });
}
