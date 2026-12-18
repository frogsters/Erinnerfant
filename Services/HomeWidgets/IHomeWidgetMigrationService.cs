namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Migrates legacy start-page Preferences (section order and section toggles) into the SQLite widget layout table
/// without losing any existing caregiver choice (issues #149, #96).
/// </summary>
public interface IHomeWidgetMigrationService
{
    /// <summary>
    /// Ensures the SQLite <see cref="Models.HomeWidgets.HomeWidgetInstance"/> table is populated.
    /// Idempotent: if rows already exist, nothing is overwritten.
    /// </summary>
    Task EnsureMigratedAsync(CancellationToken ct = default);
}
