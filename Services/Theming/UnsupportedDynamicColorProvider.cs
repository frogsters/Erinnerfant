using System.Diagnostics.CodeAnalysis;

namespace Erinnerfant.Services.Theming;

/// <summary>
/// <see cref="IDynamicColorProvider"/> for platforms without Material You (Android 11, iOS, desktop).
/// </summary>
public sealed class UnsupportedDynamicColorProvider : IDynamicColorProvider
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public bool TryGetSeed([NotNullWhen(true)] out DynamicColorSeed? seed)
    {
        seed = null;
        return false;
    }
}
