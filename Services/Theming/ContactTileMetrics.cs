namespace Erinnerfant.Services.Theming;

/// <summary>The measures of a contact tile in the start page grid for one column width (issue #41).</summary>
/// <param name="AvatarSize">Diameter of the round avatar in device-independent units.</param>
/// <param name="AreaWidth">Width of the avatar area: the avatar plus the part of the three-dot badge reaching past its edge.</param>
/// <param name="BadgeScale">Scale of the three-dot badge, anchored at its lower right corner.</param>
public readonly record struct ContactTileSize(double AvatarSize, double AreaWidth, double BadgeScale);

/// <summary>
/// Sizes the contact tiles of the start page grid so that avatar and badge always fit into their column: full size in
/// wide columns (two to three per row), a smaller avatar and badge in the narrow columns of four or five per row.
/// The quick-launch app tiles (issue #38) size their icons with the same measures.
/// </summary>
public static class ContactTileMetrics
{
    /// <summary>Diameter of the avatar in a wide column.</summary>
    public const double MaxAvatarSize = 76;

    /// <summary>Smallest avatar diameter, still comfortable to tap.</summary>
    public const double MinAvatarSize = 44;

    /// <summary>Width of the avatar area in a wide column: the avatar plus the overhang of the badge.</summary>
    public const double FullAreaWidth = 92;

    /// <summary>Smallest scale of the three-dot badge (24 dp visible in a 36 dp touch area).</summary>
    public const double MinBadgeScale = 0.75;

    private const double FullBadgeOverhang = FullAreaWidth - MaxAvatarSize;

    /// <summary>Gets the tile measures for a column that is <paramref name="columnWidth"/> wide; an unknown width gives the full size.</summary>
    public static ContactTileSize ForColumnWidth(double columnWidth)
    {
        if (!double.IsFinite(columnWidth) || columnWidth <= 0)
        {
            return new ContactTileSize(MaxAvatarSize, FullAreaWidth, 1);
        }

        var badgeScale = Math.Clamp(columnWidth / FullAreaWidth, MinBadgeScale, 1);
        var overhang = FullBadgeOverhang * badgeScale;
        var avatar = Math.Clamp(Math.Min(columnWidth, FullAreaWidth) - overhang, MinAvatarSize, MaxAvatarSize);
        return new ContactTileSize(avatar, avatar + overhang, badgeScale);
    }
}
