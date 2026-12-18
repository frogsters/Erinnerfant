namespace Erinnerfant.Models.HomeWidgets;

/// <summary>
/// Display size of a configurable start-page widget (issue #149).
/// </summary>
/// <remarks>Numeric values are stored in SQLite and must not be renumbered.</remarks>
public enum HomeWidgetSize
{
    /// <summary>Half width beside another small widget on XS/S/Normal text sizes; full width on Large/ExtraLarge or when alone.</summary>
    Small = 0,

    /// <summary>Full width with compact height.</summary>
    Wide = 1,

    /// <summary>Full width with tall presentation (for example photo or multi-row cards).</summary>
    Large = 2
}
