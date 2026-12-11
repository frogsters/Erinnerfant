using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IFeatureFlagRepository"/>.
/// </summary>
public sealed class FeatureFlagRepository : IFeatureFlagRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="FeatureFlagRepository"/> class.
    /// </summary>
    public FeatureFlagRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FeaturePackage>> GetPackagesAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var packages = await db.Table<FeaturePackage>().ToListAsync().ConfigureAwait(false);
        var flagsByPackage = (await db.Table<FeatureFlag>().ToListAsync().ConfigureAwait(false))
            .ToLookup(f => f.PackageId);

        foreach (var package in packages)
        {
            package.Features = flagsByPackage[package.Id].ToArray();
        }

        return packages;
    }

    /// <inheritdoc />
    public async Task SaveAsync(IEnumerable<FeaturePackage> packages, IEnumerable<FeatureFlag> flags)
    {
        ArgumentNullException.ThrowIfNull(packages);
        ArgumentNullException.ThrowIfNull(flags);

        var packageList = packages.ToArray();
        var flagList = flags.ToArray();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(connection =>
        {
            foreach (var package in packageList)
            {
                connection.InsertOrReplace(package);
            }

            foreach (var flag in flagList)
            {
                connection.InsertOrReplace(flag);
            }
        }).ConfigureAwait(false);
    }
}
