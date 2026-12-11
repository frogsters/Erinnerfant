using Erinnerfant.Controls;
using Erinnerfant.Services;
using Erinnerfant.ViewModels;
using Erinnerfant.Views;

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
        Routing.RegisterRoute(Routes.CreateList, typeof(CreateListPage));
        Routing.RegisterRoute(Routes.ListDetail, typeof(ListDetailPage));
        Routing.RegisterRoute(Routes.PinEntry, typeof(PinEntryPage));
        Routing.RegisterRoute(Routes.PersonEdit, typeof(PersonEditPage));
        Routing.RegisterRoute(Routes.EmergencySettings, typeof(EmergencySettingsPage));
        Routing.RegisterRoute(Routes.CallNote, typeof(CallNotePage));
        Routing.RegisterRoute(Routes.PlaceEdit, typeof(PlaceEditPage));
        Routing.RegisterRoute(Routes.VehicleEdit, typeof(VehicleEditPage));
        Routing.RegisterRoute(Routes.ContactEdit, typeof(ContactEditPage));

        FlyoutContent = new FlyoutMenu { BindingContext = flyout };
        Navigated += (_, _) => flyout.UpdateSelection(CurrentState?.Location?.OriginalString);
    }
}
