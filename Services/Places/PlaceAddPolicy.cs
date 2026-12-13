using Erinnerfant.Models;

namespace Erinnerfant.Services.Places;

/// <summary>Pure rule whether the user may add new places on the places overview (issue #77).</summary>
public static class PlaceAddPolicy
{
    /// <summary>Name of the navigation parameter that opens the place form for a new place added by the user.</summary>
    public const string UserAddParameter = "userAdd";

    /// <summary>Gets the navigation parameters of a new place added by the user.</summary>
    public static IDictionary<string, object> CreateUserAddParameters() => new Dictionary<string, object> { [UserAddParameter] = true };

    /// <summary>
    /// Gets a value indicating whether adding is offered: "Automatisch" allows it in the normal view and hides it in the
    /// simple view; "Erlaubt" and "Nicht erlaubt" apply in both views.
    /// </summary>
    public static bool CanUserAdd(PlaceAddPermission permission, bool isSimpleView) => permission switch
    {
        PlaceAddPermission.Allowed => true,
        PlaceAddPermission.Blocked => false,
        _ => !isSimpleView
    };
}
