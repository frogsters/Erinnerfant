namespace Erinnerfant.Models;

/// <summary>Origin of a <see cref="Place"/>.</summary>
/// <remarks>Stored as an integer: new members are appended only.</remarks>
public enum PlaceSource
{
    /// <summary>Defined by the admin with name, address and coordinates.</summary>
    Manual = 0,

    /// <summary>Learned from repeated stays of at least ten minutes.</summary>
    AutoDetected = 1,

    /// <summary>The vehicle of the senior; it has no fixed coordinates.</summary>
    Vehicle = 2
}
