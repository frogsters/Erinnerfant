using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Content.Res;
using Android.OS;
using AndroidX.Activity;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Theming;

namespace Erinnerfant;

/// <summary>Main Android activity hosting the MAUI app.</summary>
/// <remarks>
/// Back navigation, including the Android 11+ back gesture and predictive back, goes through the AndroidX
/// <c>OnBackPressedDispatcher</c> that <see cref="MauiAppCompatActivity"/> registers; this activity must not
/// override the deprecated <c>OnBackPressed</c>.
/// </remarks>
[Activity(
    Theme = "@style/Erinnerfant.SplashTheme",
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

        // Draw behind transparent system bars and the display cutout; MAUI's safe area handling insets the content.
        EdgeToEdge.Enable(this);
        GetService<ISystemBarService>()?.Reapply();

        // A restored activity still carries its launch intent, which was handled before.
        if (savedInstanceState is null)
        {
            ForwardCallNoteRequest(Intent);
        }
    }

    /// <inheritdoc />
    protected override void OnResume()
    {
        base.OnResume();

        // Wallpaper colors, font scale and contrast may have changed in the system settings meanwhile.
        GetService<IThemeService>()?.Refresh();
    }

    /// <inheritdoc />
    public override void OnConfigurationChanged(Configuration newConfig)
    {
        base.OnConfigurationChanged(newConfig);
        GetService<IThemeService>()?.Refresh();
    }

    /// <inheritdoc />
    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        ForwardCallNoteRequest(intent);
    }

    private static T? GetService<T>()
        where T : class => IPlatformApplication.Current?.Services.GetService<T>();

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

        GetService<IPendingCallNoteCoordinator>()?.Request(callRecordId);
    }
}
