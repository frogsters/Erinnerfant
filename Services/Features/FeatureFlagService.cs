using Erinnerfant.Data;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Features;

/// <summary>
/// Default <see cref="IFeatureFlagService"/> backed by <see cref="IFeatureFlagRepository"/>.
/// </summary>
/// <remarks>
/// Reads use an immutable snapshot that is swapped atomically, so they never block; writes are
/// serialized and persisted before the snapshot changes.
/// </remarks>
public sealed class FeatureFlagService : IFeatureFlagService, IDisposable
{
    private readonly IFeatureFlagRepository _repository;
    private readonly IPackageEntitlementProvider _entitlements;
    private readonly ILogger<FeatureFlagService> _logger;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly Dictionary<string, FeaturePackage> _packages = new(StringComparer.Ordinal);
    private readonly Dictionary<string, FeatureFlag> _flags = new(StringComparer.Ordinal);
    private volatile Snapshot _snapshot;
    private bool _isLoaded;

    /// <summary>
    /// Initializes a new instance of the <see cref="FeatureFlagService"/> class with the catalog defaults.
    /// </summary>
    public FeatureFlagService(
        IFeatureFlagRepository repository,
        IPackageEntitlementProvider entitlements,
        ILogger<FeatureFlagService> logger)
    {
        _repository = repository;
        _entitlements = entitlements;
        _logger = logger;
        _snapshot = Snapshot.FromDefaults();
        _entitlements.EntitlementsChanged += OnEntitlementsChanged;
    }

    /// <inheritdoc />
    public event EventHandler? FlagsChanged;

    /// <inheritdoc />
    public bool IsEnabled(string featureName)
    {
        var package = FeatureCatalog.FindPackageOf(featureName);
        if (package is null)
        {
            _logger.LogWarning("Unknown feature {Feature} queried; treating it as disabled", featureName);
            return false;
        }

        return _snapshot.Flags.GetValueOrDefault(featureName) && IsPackageEnabled(package.Name);
    }

    /// <inheritdoc />
    public bool IsPackageEnabled(string packageName) =>
        _snapshot.Packages.GetValueOrDefault(packageName) && IsEntitled(packageName);

    /// <inheritdoc />
    public IReadOnlyList<FeaturePackageState> GetPackages()
    {
        var snapshot = _snapshot;
        return FeatureCatalog.Packages
            .Select(package =>
            {
                var isSwitchedOn = snapshot.Packages.GetValueOrDefault(package.Name);
                var isEntitled = IsEntitled(package.Name);
                var features = package.Features
                    .Select(name =>
                    {
                        var isFlagOn = snapshot.Flags.GetValueOrDefault(name);
                        return new FeatureState(name, isFlagOn, isFlagOn && isSwitchedOn && isEntitled);
                    })
                    .ToArray();
                return new FeaturePackageState(package.Name, isSwitchedOn, isEntitled, features);
            })
            .ToArray();
    }

    /// <inheritdoc />
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _entitlements.RefreshAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Refreshing the package entitlements failed; using the cached ones");
        }

        var changed = false;
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            changed = await EnsureLoadedAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Loading the feature flags failed; using the defaults");
        }
        finally
        {
            _writeLock.Release();
        }

        if (changed)
        {
            RaiseFlagsChanged();
        }
    }

    /// <inheritdoc />
    public Task SetFeatureEnabledAsync(string featureName, bool isEnabled)
    {
        if (FeatureCatalog.FindPackageOf(featureName) is null)
        {
            throw new ArgumentException($"Unknown feature '{featureName}'.", nameof(featureName));
        }

        return UpdateAsync(() =>
        {
            var flag = _flags[featureName];
            if (flag.IsEnabled == isEnabled)
            {
                return (Array.Empty<FeaturePackage>(), Array.Empty<FeatureFlag>());
            }

            flag.IsEnabled = isEnabled;
            _logger.LogInformation("Feature {Feature} switched {State}", featureName, isEnabled ? "on" : "off");
            return (Array.Empty<FeaturePackage>(), new[] { flag });
        });
    }

    /// <inheritdoc />
    public Task SetPackageEnabledAsync(string packageName, bool isEnabled)
    {
        var definition = FeatureCatalog.Packages.FirstOrDefault(p => p.Name == packageName)
            ?? throw new ArgumentException($"Unknown feature package '{packageName}'.", nameof(packageName));

        return UpdateAsync(() =>
        {
            var package = _packages[packageName];
            var flags = definition.Features.Select(name => _flags[name]).Where(f => f.IsEnabled != isEnabled).ToArray();
            if (package.IsEnabled == isEnabled && flags.Length == 0)
            {
                return (Array.Empty<FeaturePackage>(), Array.Empty<FeatureFlag>());
            }

            package.IsEnabled = isEnabled;
            foreach (var flag in flags)
            {
                flag.IsEnabled = isEnabled;
            }

            _logger.LogInformation("Feature package {Package} switched {State}", packageName, isEnabled ? "on" : "off");
            return (new[] { package }, flags);
        });
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _entitlements.EntitlementsChanged -= OnEntitlementsChanged;
        _writeLock.Dispose();
    }

    private bool IsEntitled(string packageName)
    {
        try
        {
            return _entitlements.IsEntitled(packageName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Checking the entitlement of package {Package} failed; treating it as not entitled", packageName);
            return false;
        }
    }

    /// <summary>
    /// Applies a change to the loaded entities, persists the changed ones and publishes a new snapshot.
    /// </summary>
    /// <param name="change">Mutates the entities and returns those to store; empty when nothing changed.</param>
    private async Task UpdateAsync(Func<(FeaturePackage[] Packages, FeatureFlag[] Flags)> change)
    {
        var changed = false;
        await _writeLock.WaitAsync().ConfigureAwait(false);
        try
        {
            changed = await EnsureLoadedAsync().ConfigureAwait(false);
            var (packages, flags) = change();
            if (packages.Length > 0 || flags.Length > 0)
            {
                try
                {
                    await _repository.SaveAsync(packages, flags).ConfigureAwait(false);
                }
                catch
                {
                    // Keep the entities in line with the database, so a retry starts from the stored state.
                    _isLoaded = false;
                    throw;
                }

                PublishSnapshot();
                changed = true;
            }
        }
        finally
        {
            _writeLock.Release();
        }

        if (changed)
        {
            RaiseFlagsChanged();
        }
    }

    /// <summary>Loads and seeds the entities once; must be called while holding <see cref="_writeLock"/>.</summary>
    /// <returns><c>true</c> if a new snapshot was published.</returns>
    private async Task<bool> EnsureLoadedAsync()
    {
        if (_isLoaded)
        {
            return false;
        }

        var stored = await _repository.GetPackagesAsync().ConfigureAwait(false);
        _packages.Clear();
        _flags.Clear();
        foreach (var package in stored)
        {
            _packages[package.Name] = package;
            foreach (var flag in package.Features)
            {
                _flags[flag.Name] = flag;
            }
        }

        var (newPackages, newFlags) = SeedMissing();
        if (newPackages.Count > 0 || newFlags.Count > 0)
        {
            await _repository.SaveAsync(newPackages, newFlags).ConfigureAwait(false);
            _logger.LogInformation(
                "Seeded {PackageCount} feature packages and {FlagCount} feature flags",
                newPackages.Count,
                newFlags.Count);
        }

        _isLoaded = true;
        PublishSnapshot();
        return true;
    }

    /// <summary>Adds catalog entries missing in the loaded entities and repairs moved features.</summary>
    private (List<FeaturePackage> Packages, List<FeatureFlag> Flags) SeedMissing()
    {
        var newPackages = new List<FeaturePackage>();
        var newFlags = new List<FeatureFlag>();
        foreach (var definition in FeatureCatalog.Packages)
        {
            if (!_packages.TryGetValue(definition.Name, out var package))
            {
                package = new FeaturePackage { Id = Guid.NewGuid(), Name = definition.Name, IsEnabled = definition.IsEnabledByDefault };
                _packages[definition.Name] = package;
                newPackages.Add(package);
            }

            foreach (var name in definition.Features)
            {
                if (!_flags.TryGetValue(name, out var flag))
                {
                    flag = new FeatureFlag { Id = Guid.NewGuid(), Name = name, IsEnabled = definition.IsEnabledByDefault, PackageId = package.Id };
                    _flags[name] = flag;
                    newFlags.Add(flag);
                }
                else if (flag.PackageId != package.Id)
                {
                    flag.PackageId = package.Id;
                    newFlags.Add(flag);
                }
            }
        }

        return (newPackages, newFlags);
    }

    private void PublishSnapshot() => _snapshot = new Snapshot(
        _packages.ToDictionary(p => p.Key, p => p.Value.IsEnabled, StringComparer.Ordinal),
        _flags.ToDictionary(f => f.Key, f => f.Value.IsEnabled, StringComparer.Ordinal));

    private void OnEntitlementsChanged(object? sender, EventArgs e) => RaiseFlagsChanged();

    private void RaiseFlagsChanged()
    {
        try
        {
            FlagsChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "A feature flag subscriber failed");
        }
    }

    /// <summary>Immutable view of the switches, keyed by package and feature name.</summary>
    private sealed record Snapshot(IReadOnlyDictionary<string, bool> Packages, IReadOnlyDictionary<string, bool> Flags)
    {
        public static Snapshot FromDefaults() => new(
            FeatureCatalog.Packages.ToDictionary(p => p.Name, p => p.IsEnabledByDefault, StringComparer.Ordinal),
            FeatureCatalog.Packages
                .SelectMany(p => p.Features.Select(f => (Feature: f, p.IsEnabledByDefault)))
                .ToDictionary(x => x.Feature, x => x.IsEnabledByDefault, StringComparer.Ordinal));
    }
}
