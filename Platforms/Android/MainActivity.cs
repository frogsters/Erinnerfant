using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Erinnerfant.Services.Calls;

namespace Erinnerfant;

/// <summary>Main Android activity hosting the MAUI app.</summary>
[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    /// <inheritdoc />
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // A restored activity still carries its launch intent, which was handled before.
        if (savedInstanceState is null)
        {
            ForwardCallNoteRequest(Intent);
        }
    }

    /// <inheritdoc />
    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        ForwardCallNoteRequest(intent);
    }

    /// <summary>
    /// Hands a tap on the "Worum ging es?" notification to the <see cref="IPendingCallNoteCoordinator"/>;
    /// the UI opens the call note page once the shell is shown.
    /// </summary>
    private static void ForwardCallNoteRequest(Intent? intent)
    {
        if (intent is null
            || intent.Flags.HasFlag(ActivityFlags.LaunchedFromHistory)
            || !CallNoteLaunch.TryParse(intent.Action, intent.GetStringExtra(CallNoteLaunch.CallRecordIdExtra), out var callRecordId))
        {
            return;
        }

        IPlatformApplication.Current?.Services.GetService<IPendingCallNoteCoordinator>()?.Request(callRecordId);
    }
}
