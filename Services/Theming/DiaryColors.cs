namespace Erinnerfant.Services.Theming;

/// <summary>
/// The tints of the diary entry types (issue #55) for one palette: bluish calls, greenish trips and warm neutral notes,
/// each with an icon color that stays clearly visible on its tint. Texts use the palette's text colors.
/// </summary>
/// <param name="CallTint">Background of call entries.</param>
/// <param name="CallIcon">Icon color of call entries.</param>
/// <param name="TripTint">Background of trip entries.</param>
/// <param name="TripIcon">Icon color of trip entries.</param>
/// <param name="NoteTint">Background of personal notes.</param>
/// <param name="NoteIcon">Icon color of personal notes.</param>
public sealed record DiaryColors(RgbColor CallTint, RgbColor CallIcon, RgbColor TripTint, RgbColor TripIcon, RgbColor NoteTint, RgbColor NoteIcon)
{
    /// <summary>Resource key of <see cref="CallTint"/>.</summary>
    public const string CallTintKey = "DiaryCallTint";

    /// <summary>Resource key of <see cref="CallIcon"/>.</summary>
    public const string CallIconKey = "DiaryCallIcon";

    /// <summary>Resource key of <see cref="TripTint"/>.</summary>
    public const string TripTintKey = "DiaryTripTint";

    /// <summary>Resource key of <see cref="TripIcon"/>.</summary>
    public const string TripIconKey = "DiaryTripIcon";

    /// <summary>Resource key of <see cref="NoteTint"/>.</summary>
    public const string NoteTintKey = "DiaryNoteTint";

    /// <summary>Resource key of <see cref="NoteIcon"/>.</summary>
    public const string NoteIconKey = "DiaryNoteIcon";

    private static readonly DiaryColors LightNormal = new(
        RgbColor.Parse("#EAF2FB"), RgbColor.Parse("#1D5BBF"), RgbColor.Parse("#EAF6EE"), RgbColor.Parse("#1E7A3C"), RgbColor.Parse("#F7F3EC"), RgbColor.Parse("#6B5536"));

    private static readonly DiaryColors DarkNormal = new(
        RgbColor.Parse("#17243A"), RgbColor.Parse("#8DB6F5"), RgbColor.Parse("#15281D"), RgbColor.Parse("#7FCB97"), RgbColor.Parse("#26221D"), RgbColor.Parse("#D8C3A5"));

    private static readonly DiaryColors LightHigh = new(
        RgbColor.Parse("#E3EDFF"), RgbColor.Parse("#0A2A66"), RgbColor.Parse("#E2F3E7"), RgbColor.Parse("#0B4D20"), RgbColor.Parse("#F3EEE4"), RgbColor.Parse("#3D2E1A"));

    private static readonly DiaryColors DarkHigh = new(
        RgbColor.Parse("#001A40"), RgbColor.White, RgbColor.Parse("#00240F"), RgbColor.White, RgbColor.Parse("#1F1A12"), RgbColor.White);

    /// <summary>Gets the diary colors of <paramref name="palette"/>.</summary>
    public static DiaryColors For(PaletteKind palette) => palette switch
    {
        PaletteKind.LightNormal => LightNormal,
        PaletteKind.DarkNormal => DarkNormal,
        PaletteKind.LightHigh => LightHigh,
        _ => DarkHigh
    };

    /// <summary>Gets the colors as resources by key.</summary>
    public IReadOnlyDictionary<string, RgbColor> ToResources() => new Dictionary<string, RgbColor>
    {
        [CallTintKey] = CallTint,
        [CallIconKey] = CallIcon,
        [TripTintKey] = TripTint,
        [TripIconKey] = TripIcon,
        [NoteTintKey] = NoteTint,
        [NoteIconKey] = NoteIcon
    };
}
