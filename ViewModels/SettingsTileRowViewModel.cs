namespace Erinnerfant.ViewModels;

/// <summary>
/// One row of the settings start page: up to two tiles that share the row height.
/// </summary>
public sealed class SettingsTileRowViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsTileRowViewModel"/> class.
    /// </summary>
    /// <param name="left">The tile in the left column.</param>
    /// <param name="right">The tile in the right column, or <c>null</c> for the last row of an odd number of tiles.</param>
    public SettingsTileRowViewModel(SettingsTileViewModel left, SettingsTileViewModel? right)
    {
        Left = left;
        Right = right;
    }

    /// <summary>Gets the tile in the left column.</summary>
    public SettingsTileViewModel Left { get; }

    /// <summary>Gets the tile in the right column, or <c>null</c> if the row has only one tile.</summary>
    public SettingsTileViewModel? Right { get; }

    /// <summary>Gets a value indicating whether the right column shows a tile.</summary>
    public bool HasRight => Right is not null;
}
