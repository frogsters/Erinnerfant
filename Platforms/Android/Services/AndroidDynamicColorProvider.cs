using System.Diagnostics.CodeAnalysis;
using System.Runtime.Versioning;
using Android.Content;
using AndroidX.Core.Content;
using Erinnerfant.Services.Theming;
using Microsoft.Extensions.Logging;
using SystemColor = Android.Resource.Color;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// Reads the Material You tonal palettes (<c>system_accent1_*</c>, <c>system_accent2_*</c>,
/// <c>system_neutral1_*</c>, <c>system_neutral2_*</c>) that Android 12+ derives from the wallpaper.
/// On Android 11 no tokens exist and the app keeps its signature palettes.
/// </summary>
public sealed class AndroidDynamicColorProvider : IDynamicColorProvider
{
    private readonly ILogger<AndroidDynamicColorProvider> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidDynamicColorProvider"/> class.
    /// </summary>
    public AndroidDynamicColorProvider(ILogger<AndroidDynamicColorProvider> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsSupported => OperatingSystem.IsAndroidVersionAtLeast(31);

    /// <inheritdoc />
    public bool TryGetSeed([NotNullWhen(true)] out DynamicColorSeed? seed)
    {
        seed = null;
        if (!OperatingSystem.IsAndroidVersionAtLeast(31))
        {
            return false;
        }

        try
        {
            seed = MaterialYouTokens.Read(Platform.AppContext);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading the Material You colors failed; keeping the Erinnerfant palette");
            return false;
        }
    }

    /// <summary>Resource ids of the system color tokens, ordered like <see cref="TonalPalette.Shades"/>.</summary>
    [SupportedOSPlatform("android31.0")]
    private static class MaterialYouTokens
    {
        private static readonly int[] Accent1 =
        {
            SystemColor.SystemAccent10, SystemColor.SystemAccent110, SystemColor.SystemAccent150,
            SystemColor.SystemAccent1100, SystemColor.SystemAccent1200, SystemColor.SystemAccent1300,
            SystemColor.SystemAccent1400, SystemColor.SystemAccent1500, SystemColor.SystemAccent1600,
            SystemColor.SystemAccent1700, SystemColor.SystemAccent1800, SystemColor.SystemAccent1900,
            SystemColor.SystemAccent11000
        };

        private static readonly int[] Accent2 =
        {
            SystemColor.SystemAccent20, SystemColor.SystemAccent210, SystemColor.SystemAccent250,
            SystemColor.SystemAccent2100, SystemColor.SystemAccent2200, SystemColor.SystemAccent2300,
            SystemColor.SystemAccent2400, SystemColor.SystemAccent2500, SystemColor.SystemAccent2600,
            SystemColor.SystemAccent2700, SystemColor.SystemAccent2800, SystemColor.SystemAccent2900,
            SystemColor.SystemAccent21000
        };

        private static readonly int[] Neutral1 =
        {
            SystemColor.SystemNeutral10, SystemColor.SystemNeutral110, SystemColor.SystemNeutral150,
            SystemColor.SystemNeutral1100, SystemColor.SystemNeutral1200, SystemColor.SystemNeutral1300,
            SystemColor.SystemNeutral1400, SystemColor.SystemNeutral1500, SystemColor.SystemNeutral1600,
            SystemColor.SystemNeutral1700, SystemColor.SystemNeutral1800, SystemColor.SystemNeutral1900,
            SystemColor.SystemNeutral11000
        };

        private static readonly int[] Neutral2 =
        {
            SystemColor.SystemNeutral20, SystemColor.SystemNeutral210, SystemColor.SystemNeutral250,
            SystemColor.SystemNeutral2100, SystemColor.SystemNeutral2200, SystemColor.SystemNeutral2300,
            SystemColor.SystemNeutral2400, SystemColor.SystemNeutral2500, SystemColor.SystemNeutral2600,
            SystemColor.SystemNeutral2700, SystemColor.SystemNeutral2800, SystemColor.SystemNeutral2900,
            SystemColor.SystemNeutral21000
        };

        public static DynamicColorSeed Read(Context context) =>
            new(ReadPalette(context, Accent1), ReadPalette(context, Accent2), ReadPalette(context, Neutral1), ReadPalette(context, Neutral2));

        private static TonalPalette ReadPalette(Context context, int[] resourceIds) =>
            new(TonalPalette.Shades
                .Select((shade, index) => (shade, color: RgbColor.FromArgb(ContextCompat.GetColor(context, resourceIds[index]))))
                .ToDictionary(entry => entry.shade, entry => entry.color));
    }
}
