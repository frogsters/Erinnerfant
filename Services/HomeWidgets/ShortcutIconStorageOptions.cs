namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Storage location where <see cref="IShortcutIconService"/> keeps cached favicons and picked shortcut photos (issue #160).
/// </summary>
/// <param name="FolderPath">Absolute directory path for stored shortcut icons.</param>
public sealed record ShortcutIconStorageOptions(string FolderPath)
{
    /// <summary>Default subfolder name beneath the app data directory.</summary>
    public const string DefaultFolderName = "shortcut-icons";
}
