using Foundation;

namespace Erinnerfant;

/// <summary>Application delegate bootstrapping the MAUI app on Apple platforms.</summary>
[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
    /// <inheritdoc />
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
