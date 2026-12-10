namespace Erinnerfant;

/// <summary>
/// Application root hosting the <see cref="AppShell"/>.
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// Initializes a new instance of the <see cref="App"/> class.
    /// </summary>
    public App()
    {
        InitializeComponent();
    }

    /// <inheritdoc />
    protected override Window CreateWindow(IActivationState? activationState) => new(new AppShell());
}
