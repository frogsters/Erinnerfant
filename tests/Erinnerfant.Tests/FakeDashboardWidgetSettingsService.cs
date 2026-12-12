using Erinnerfant.Models;
using Erinnerfant.Services.Settings;

namespace Erinnerfant.Tests;

internal sealed class FakeDashboardWidgetSettingsService : IDashboardWidgetSettingsService
{
    public FakeDashboardWidgetSettingsService(DashboardWidgetSettings? settings = null)
    {
        Current = settings ?? new DashboardWidgetSettings();
    }

    public event EventHandler<DashboardWidgetSettings>? Changed;

    public DashboardWidgetSettings Current { get; private set; }

    public int SaveCount { get; private set; }

    public void Save(DashboardWidgetSettings settings)
    {
        Current = settings;
        SaveCount++;
        Changed?.Invoke(this, settings);
    }
}
