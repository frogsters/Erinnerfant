namespace Erinnerfant.Models;

/// <summary>
/// Country or origin group of a configured news source (issue #120).
/// </summary>
public enum NewsCountry
{
    /// <summary>Austria (AT).</summary>
    Austria,

    /// <summary>Germany (DE).</summary>
    Germany,

    /// <summary>Switzerland (CH).</summary>
    Switzerland,

    /// <summary>User-defined custom RSS or Atom feed.</summary>
    Custom
}
