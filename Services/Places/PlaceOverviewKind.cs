namespace Erinnerfant.Services.Places;

/// <summary>What an entry of the places overview stands for (issue #77).</summary>
public enum PlaceOverviewKind
{
    /// <summary>A confirmed place (<see cref="Models.PlaceStatus.Active"/>).</summary>
    Place,

    /// <summary>An automatically detected place waiting for the admin (<see cref="Models.PlaceStatus.Suggested"/>).</summary>
    Suggestion,

    /// <summary>A recurring stay that has no name yet (a cluster without place).</summary>
    UnnamedCluster,

    /// <summary>A vehicle; it is only listed, never drawn on the map.</summary>
    Vehicle
}
