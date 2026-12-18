using Erinnerfant.Models;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// Maps <see cref="CapabilityProfile"/> to and from stored key/value pairs (issue #129).
/// </summary>
public static class CapabilityProfileStorage
{
    /// <summary>Key of <see cref="CapabilityProfile.Vision"/>.</summary>
    public const string VisionKey = "setup.capability.vision";

    /// <summary>Key of <see cref="CapabilityProfile.Hearing"/>.</summary>
    public const string HearingKey = "setup.capability.hearing";

    /// <summary>Key of <see cref="CapabilityProfile.Dexterity"/>.</summary>
    public const string DexterityKey = "setup.capability.dexterity";

    /// <summary>Key of <see cref="CapabilityProfile.Memory"/>.</summary>
    public const string MemoryKey = "setup.capability.memory";

    /// <summary>Key of <see cref="CapabilityProfile.PhoneExperience"/>.</summary>
    public const string PhoneExperienceKey = "setup.capability.phoneExperience";

    /// <summary>Key marking that a capability assessment has been saved at least once.</summary>
    public const string SavedFlagKey = "setup.capability.saved";

    private static readonly CapabilityProfile Defaults = new();

    /// <summary>Converts <paramref name="profile"/> into key/value pairs for storage.</summary>
    public static IReadOnlyDictionary<string, string> ToStoredValues(CapabilityProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return new Dictionary<string, string>
        {
            [VisionKey] = profile.Vision.ToString(),
            [HearingKey] = profile.Hearing.ToString(),
            [DexterityKey] = profile.Dexterity.ToString(),
            [MemoryKey] = profile.Memory.ToString(),
            [PhoneExperienceKey] = profile.PhoneExperience.ToString(),
            [SavedFlagKey] = "true",
        };
    }

    /// <summary>Reads a <see cref="CapabilityProfile"/> from stored values, falling back to defaults when missing or invalid.</summary>
    public static CapabilityProfile FromStoredValues(Func<string, string?> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        return new CapabilityProfile(
            Vision: ReadLevel(read, VisionKey, Defaults.Vision),
            Hearing: ReadLevel(read, HearingKey, Defaults.Hearing),
            Dexterity: ReadLevel(read, DexterityKey, Defaults.Dexterity),
            Memory: ReadLevel(read, MemoryKey, Defaults.Memory),
            PhoneExperience: ReadLevel(read, PhoneExperienceKey, Defaults.PhoneExperience));
    }

    /// <summary>Gets a value indicating whether the stored values contain a saved assessment.</summary>
    public static bool IsSaved(Func<string, string?> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        return string.Equals(read(SavedFlagKey), "true", StringComparison.OrdinalIgnoreCase);
    }

    private static CapabilityLevel ReadLevel(Func<string, string?> read, string key, CapabilityLevel fallback)
    {
        var raw = read(key);
        return Enum.TryParse<CapabilityLevel>(raw, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : fallback;
    }
}
