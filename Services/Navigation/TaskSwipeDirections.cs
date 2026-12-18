using Erinnerfant.Models;

namespace Erinnerfant.Services.Navigation;

/// <summary>Maps the secondary actions of a task card to the swipe directions it offers (issue #152).</summary>
public static class TaskSwipeDirections
{
    /// <summary>Gets the directions a task card offers: "Ausblenden" to the left, "Später erinnern" to the right.</summary>
    public static HorizontalSwipeDirections From(ProactiveCardSecondaryActions offered)
    {
        var directions = HorizontalSwipeDirections.None;
        if (offered.HasFlag(ProactiveCardSecondaryActions.Dismiss))
        {
            directions |= HorizontalSwipeDirections.Left;
        }

        if (offered.HasFlag(ProactiveCardSecondaryActions.Later))
        {
            directions |= HorizontalSwipeDirections.Right;
        }

        return directions;
    }
}
