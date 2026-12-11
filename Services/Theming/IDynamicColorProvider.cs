using System.Diagnostics.CodeAnalysis;

namespace Erinnerfant.Services.Theming;

/// <summary>
/// Supplies Material You system color tokens when the platform supports them.
/// </summary>
public interface IDynamicColorProvider
{
    /// <summary>
    /// Gets whether the platform exposes Material You dynamic colors (Android 12 / API 31 and newer).
    /// </summary>
    bool IsSupported { get; }

    /// <summary>
    /// Tries to read the current Material You tokens. Returns <c>false</c> when they are unavailable or
    /// cannot be read; the app then keeps its signature palettes.
    /// </summary>
    bool TryGetSeed([NotNullWhen(true)] out DynamicColorSeed? seed);
}
