using Erinnerfant.Models;

namespace Erinnerfant.Services.Places;

/// <summary>What happens with a cluster after a new stay, see <see cref="PlaceSuggestionPolicy.Decide"/>.</summary>
public enum PlaceDecisionKind
{
    /// <summary>Too few visits yet: only the cluster is updated.</summary>
    Collect,

    /// <summary>The stay belongs to an existing place, which gets the visit.</summary>
    LinkToPlace,

    /// <summary>The admin deleted the place at this location: never suggest it again.</summary>
    Suppress,

    /// <summary>Enough visits: suggest a new automatically detected place.</summary>
    Suggest
}

/// <summary>Result of <see cref="PlaceSuggestionPolicy.Decide"/>.</summary>
/// <param name="Kind">The decision.</param>
/// <param name="Place">The existing place for <see cref="PlaceDecisionKind.LinkToPlace"/> and, if known, <see cref="PlaceDecisionKind.Suppress"/>.</param>
public sealed record PlaceDecision(PlaceDecisionKind Kind, Place? Place = null);
