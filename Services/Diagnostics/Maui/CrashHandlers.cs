namespace Erinnerfant.Services.Diagnostics.Maui;

/// <summary>
/// Hooks the global .NET and Android exception handlers up to a <see cref="CrashLog"/>.
/// </summary>
public static class CrashHandlers
{
    /// <summary>
    /// Installs the handlers; call it first in <see cref="MauiProgram.CreateMauiApp"/> so crashes
    /// while building the services or creating the first window are recorded as well.
    /// </summary>
    public static void Install(CrashLog crashLog)
    {
        ArgumentNullException.ThrowIfNull(crashLog);

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception exception)
            {
                crashLog.Record("AppDomain.UnhandledException", exception);
            }
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
            crashLog.Record("TaskScheduler.UnobservedTaskException", e.Exception);
#if ANDROID
        Android.Runtime.AndroidEnvironment.UnhandledExceptionRaiser += (_, e) =>
            crashLog.Record("AndroidEnvironment.UnhandledExceptionRaiser", e.Exception);
#endif
    }
}
