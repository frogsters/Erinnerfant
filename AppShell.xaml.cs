using Erinnerfant.Controls;
using Erinnerfant.ViewModels;

namespace Erinnerfant;

/// <summary>
/// Shell with a flyout menu for the top-level pages.
/// </summary>
public partial class AppShell : Shell
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AppShell"/> class.
    /// </summary>
    public AppShell(FlyoutViewModel flyout)
    {
        InitializeComponent();

        FlyoutContent = new FlyoutMenu { BindingContext = flyout };
        Navigated += (_, _) => flyout.UpdateSelection(CurrentState?.Location?.OriginalString);
    }
}
