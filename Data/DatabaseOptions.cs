namespace Erinnerfant.Data;

/// <summary>
/// Configuration of the local SQLite database.
/// </summary>
/// <param name="DatabasePath">Absolute path of the database file.</param>
public sealed record DatabaseOptions(string DatabasePath)
{
    /// <summary>File name of the database inside the app data directory.</summary>
    public const string DefaultFileName = "erinnerfant.db3";
}
