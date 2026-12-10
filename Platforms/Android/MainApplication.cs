using Android.App;
using Android.Runtime;

namespace Erinnerfant;

/// <summary>Android application entry point that bootstraps the MAUI app.</summary>
[Application]
public class MainApplication : MauiApplication
{
    /// <summary>Initializes a new instance of the <see cref="MainApplication"/> class.</summary>
    public MainApplication(IntPtr handle, JniHandleOwnership ownership)
        : base(handle, ownership)
    {
    }

    /// <inheritdoc />
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
