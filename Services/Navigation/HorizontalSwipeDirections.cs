namespace Erinnerfant.Services.Navigation;

/// <summary>
/// Which directions a sideways drag may run an action in (issues #152, #158). A direction that is not offered only
/// gives way a little.
/// </summary>
[Flags]
public enum HorizontalSwipeDirections
{
    /// <summary>Neither direction runs an action.</summary>
    None = 0,

    /// <summary>A drag to the left runs an action.</summary>
    Left = 1,

    /// <summary>A drag to the right runs an action.</summary>
    Right = 2
}
