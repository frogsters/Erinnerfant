namespace Erinnerfant.Models;

/// <summary>
/// Purpose of a <see cref="List"/>; determines its label and icon only, not its behavior.
/// </summary>
/// <remarks>Values are stored as integers, so new members must be appended.</remarks>
public enum ListType
{
    /// <summary>Things to buy.</summary>
    Shopping,

    /// <summary>Things to pack, e.g. for a trip.</summary>
    Packing,

    /// <summary>Things to get done.</summary>
    Tasks,

    /// <summary>Errands to run.</summary>
    Errands,

    /// <summary>A simple note of medications; deliberately without any intake schedule.</summary>
    Medications,

    /// <summary>Anything else.</summary>
    Other
}
