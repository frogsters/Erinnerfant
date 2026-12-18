namespace Erinnerfant.Services.Phone;

/// <summary>
/// Derives initials and a calm fallback color index for a contact avatar (issues #133, #134).
/// Shared between the MAUI <c>AvatarView</c> and the native Android call screen so both look identical.
/// </summary>
public static class AvatarInitials
{
    /// <summary>
    /// Returns 1–2 uppercase initials for a contact name, or <c>null</c> when the input is blank,
    /// a phone number, or a generic unknown-caller label (in which case a person silhouette is shown).
    /// </summary>
    public static string? FromName(string? displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return null;
        }

        var trimmed = displayName.Trim();
        if (trimmed.StartsWith("Unbekannt", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var parts = trimmed.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var letters = new List<char>(2);
        foreach (var part in parts)
        {
            foreach (var ch in part)
            {
                if (char.IsLetter(ch))
                {
                    letters.Add(char.ToUpperInvariant(ch));
                    break;
                }
            }

            if (letters.Count == 2)
            {
                break;
            }
        }

        return letters.Count == 0 ? null : new string(letters.ToArray());
    }

    /// <summary>
    /// Returns a stable index in <c>[0, paletteSize)</c> derived from <paramref name="displayName"/>.
    /// </summary>
    public static int PaletteIndex(string? displayName, int paletteSize)
    {
        if (paletteSize <= 0 || string.IsNullOrWhiteSpace(displayName))
        {
            return 0;
        }

        unchecked
        {
            uint hash = 2166136261;
            foreach (var ch in displayName.Trim().ToUpperInvariant())
            {
                hash ^= ch;
                hash *= 16777619;
            }

            return (int)(hash % (uint)paletteSize);
        }
    }
}
