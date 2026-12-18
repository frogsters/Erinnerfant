namespace Erinnerfant.Services.Theming;

/// <summary>
/// The colors of one palette, independent of the UI framework. Property names match <see cref="ThemeColorKeys"/>.
/// </summary>
public sealed record ThemePalette(
    RgbColor PageBackground,
    RgbColor Surface,
    RgbColor SurfaceStroke,
    RgbColor InputBackground,
    RgbColor InputStroke,
    RgbColor FocusBackground,
    RgbColor TextPrimary,
    RgbColor TextSecondary,
    RgbColor TextPlaceholder,
    RgbColor Primary,
    RgbColor OnPrimary,
    RgbColor PrimaryPressed,
    RgbColor SecondaryPressed,
    RgbColor Danger,
    RgbColor DisabledBackground,
    RgbColor DisabledText,
    RgbColor Emergency,
    RgbColor OnEmergency,
    RgbColor EmergencyPressed,
    RgbColor EmergencyStroke,
    RgbColor OngoingCallBanner,
    RgbColor OnOngoingCallBanner)
{
    /// <summary>Gets every resource key a palette defines, in declaration order.</summary>
    public static IReadOnlyList<string> Keys { get; } = new[]
    {
        ThemeColorKeys.PageBackground, ThemeColorKeys.Surface, ThemeColorKeys.SurfaceStroke,
        ThemeColorKeys.InputBackground, ThemeColorKeys.InputStroke, ThemeColorKeys.FocusBackground,
        ThemeColorKeys.TextPrimary, ThemeColorKeys.TextSecondary, ThemeColorKeys.TextPlaceholder,
        ThemeColorKeys.Primary, ThemeColorKeys.OnPrimary, ThemeColorKeys.PrimaryPressed,
        ThemeColorKeys.SecondaryPressed, ThemeColorKeys.Danger, ThemeColorKeys.DisabledBackground,
        ThemeColorKeys.DisabledText, ThemeColorKeys.Emergency, ThemeColorKeys.OnEmergency,
        ThemeColorKeys.EmergencyPressed, ThemeColorKeys.EmergencyStroke,
        ThemeColorKeys.OngoingCallBanner, ThemeColorKeys.OnOngoingCallBanner
    };

    /// <summary>Creates a palette by looking up every key in <see cref="Keys"/>.</summary>
    /// <param name="lookup">Returns the color stored for a key.</param>
    public static ThemePalette FromLookup(Func<string, RgbColor> lookup)
    {
        ArgumentNullException.ThrowIfNull(lookup);
        return new(
            lookup(ThemeColorKeys.PageBackground),
            lookup(ThemeColorKeys.Surface),
            lookup(ThemeColorKeys.SurfaceStroke),
            lookup(ThemeColorKeys.InputBackground),
            lookup(ThemeColorKeys.InputStroke),
            lookup(ThemeColorKeys.FocusBackground),
            lookup(ThemeColorKeys.TextPrimary),
            lookup(ThemeColorKeys.TextSecondary),
            lookup(ThemeColorKeys.TextPlaceholder),
            lookup(ThemeColorKeys.Primary),
            lookup(ThemeColorKeys.OnPrimary),
            lookup(ThemeColorKeys.PrimaryPressed),
            lookup(ThemeColorKeys.SecondaryPressed),
            lookup(ThemeColorKeys.Danger),
            lookup(ThemeColorKeys.DisabledBackground),
            lookup(ThemeColorKeys.DisabledText),
            lookup(ThemeColorKeys.Emergency),
            lookup(ThemeColorKeys.OnEmergency),
            lookup(ThemeColorKeys.EmergencyPressed),
            lookup(ThemeColorKeys.EmergencyStroke),
            lookup(ThemeColorKeys.OngoingCallBanner),
            lookup(ThemeColorKeys.OnOngoingCallBanner));
    }

    /// <summary>Gets the color stored for <paramref name="key"/>.</summary>
    /// <exception cref="KeyNotFoundException"><paramref name="key"/> is not a palette key.</exception>
    public RgbColor this[string key] => key switch
    {
        ThemeColorKeys.PageBackground => PageBackground,
        ThemeColorKeys.Surface => Surface,
        ThemeColorKeys.SurfaceStroke => SurfaceStroke,
        ThemeColorKeys.InputBackground => InputBackground,
        ThemeColorKeys.InputStroke => InputStroke,
        ThemeColorKeys.FocusBackground => FocusBackground,
        ThemeColorKeys.TextPrimary => TextPrimary,
        ThemeColorKeys.TextSecondary => TextSecondary,
        ThemeColorKeys.TextPlaceholder => TextPlaceholder,
        ThemeColorKeys.Primary => Primary,
        ThemeColorKeys.OnPrimary => OnPrimary,
        ThemeColorKeys.PrimaryPressed => PrimaryPressed,
        ThemeColorKeys.SecondaryPressed => SecondaryPressed,
        ThemeColorKeys.Danger => Danger,
        ThemeColorKeys.DisabledBackground => DisabledBackground,
        ThemeColorKeys.DisabledText => DisabledText,
        ThemeColorKeys.Emergency => Emergency,
        ThemeColorKeys.OnEmergency => OnEmergency,
        ThemeColorKeys.EmergencyPressed => EmergencyPressed,
        ThemeColorKeys.EmergencyStroke => EmergencyStroke,
        ThemeColorKeys.OngoingCallBanner => OngoingCallBanner,
        ThemeColorKeys.OnOngoingCallBanner => OnOngoingCallBanner,
        _ => throw new KeyNotFoundException($"'{key}' is not a palette key.")
    };

    /// <summary>Returns a copy in which <paramref name="key"/> has the color <paramref name="color"/>.</summary>
    public ThemePalette With(string key, RgbColor color) =>
        FromLookup(k => k == key ? color : this[k]);
}
