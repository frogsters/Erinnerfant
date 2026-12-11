using Erinnerfant.Services.Theming;

namespace Erinnerfant;

/// <summary>
/// Application root; the window and the access rules are handled by <see cref="AppAccessCoordinator"/>.
/// </summary>
public partial class App : Application
{
    private readonly AppAccessCoordinator _access;

    /// <summary>
    /// Initializes a new instance of the <see cref="App"/> class and applies the saved appearance.
    /// </summary>
    public App(AppAccessCoordinator access, IThemeService themeService)
    {
        _access = access;
        InitializeComponent();
        themeService.Initialize();
    }

    /// <inheritdoc />
    protected override Window CreateWindow(IActivationState? activationState) => _access.CreateWindow();
}
