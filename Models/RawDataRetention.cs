namespace Erinnerfant.Models;

/// <summary>How long raw trips are kept; the value is the number of months.</summary>
/// <remarks>Stored as an integer: new members are appended only.</remarks>
public enum RawDataRetention
{
    /// <summary>One year.</summary>
    TwelveMonths = 12,

    /// <summary>Two years (default).</summary>
    TwentyFourMonths = 24,

    /// <summary>Three years.</summary>
    ThirtySixMonths = 36
}
