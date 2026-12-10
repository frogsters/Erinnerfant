using Erinnerfant.Services.Theming;

namespace Erinnerfant;

/// <summary>
/// Application root hosting the <see cref="AppShell"/>.
/// </summary>
public partial class App : Application
{
    private readonly IServiceProvider _services;

    /// <summary>
    /// Initializes a new instance of the <see cref="App"/> class and applies the saved appearance.
    /// </summary>
    public App(IServiceProvider services, IThemeService themeService)
    {
        _services = services;
        InitializeComponent();
        themeService.Initialize();
    }

    /// <inheritdoc />
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(_services.GetRequiredService<AppShell>());
}
