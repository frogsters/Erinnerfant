using Erinnerfant.Models;
using Erinnerfant.Services.Settings;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Decides where the game exit actions "Später weiter" and "Beenden" are offered (issue #136, DESIGN.md 13.9).
/// The pause overlay opened by the back arrow or the Android back button always offers them. Depending on the
/// capability assessment area "Handy-Erfahrung" they are additionally shown in the game footer.
/// </summary>
public interface IGameExitPlacementPolicy
{
    /// <summary>Gets a value indicating whether the exit actions are also shown in the game footer.</summary>
    bool ShowsExitActionsInFooter { get; }
}

/// <summary>
/// Default <see cref="IGameExitPlacementPolicy"/>: only the most experienced level of "Handy-Erfahrung"
/// (<see cref="CapabilityLevel.Independent"/>) keeps the exit actions in the pause overlay alone.
/// </summary>
public sealed class GameExitPlacementPolicy : IGameExitPlacementPolicy
{
    private readonly ICapabilityProfileStore _profiles;

    /// <summary>
    /// Initializes a new instance of the <see cref="GameExitPlacementPolicy"/> class.
    /// </summary>
    public GameExitPlacementPolicy(ICapabilityProfileStore profiles)
    {
        _profiles = profiles;
    }

    /// <inheritdoc />
    public bool ShowsExitActionsInFooter => ShowsExitActionsInFooterFor(_profiles.Current.PhoneExperience);

    /// <summary>Pure rule: footer exit buttons for every level except <see cref="CapabilityLevel.Independent"/>.</summary>
    public static bool ShowsExitActionsInFooterFor(CapabilityLevel phoneExperience) =>
        phoneExperience != CapabilityLevel.Independent;
}
