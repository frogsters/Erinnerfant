using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the flyout menu listing all top-level pages.
/// </summary>
public class FlyoutViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FlyoutViewModel"/> class.
    /// </summary>
    public FlyoutViewModel(INavigationService navigation)
    {
        Items = new[]
        {
            new NavigationItemViewModel(Routes.Main, AppResources.NavStart, Icons.Home, navigation.GoToAsync),
            new NavigationItemViewModel(Routes.LogEvent, AppResources.NavLogEvent, Icons.LogEvent, navigation.GoToAsync),
            new NavigationItemViewModel(Routes.Recall, AppResources.NavRecall, Icons.Recall, navigation.GoToAsync),
            new NavigationItemViewModel(Routes.Appointments, AppResources.NavAppointments, Icons.Appointments, navigation.GoToAsync),
            new NavigationItemViewModel(Routes.Lists, AppResources.NavLists, Icons.Lists, navigation.GoToAsync),
            new NavigationItemViewModel(Routes.Setup, AppResources.NavSetup, Icons.Setup, navigation.GoToAsync),
            new NavigationItemViewModel(Routes.Settings, AppResources.NavSettings, Icons.Settings, navigation.GoToAsync)
        };
    }

    /// <summary>Gets the menu entries.</summary>
    public IReadOnlyList<NavigationItemViewModel> Items { get; }

    /// <summary>Marks the entry for the page shown at <paramref name="location"/> (e.g. <c>//MainPage</c>).</summary>
    public void UpdateSelection(string? location)
    {
        var route = location?.Trim('/').Split('/').FirstOrDefault();
        foreach (var item in Items)
        {
            item.IsSelected = item.Route == route;
        }
    }
}
