using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Content.Res;
using Android.OS;
using Android.Views;
using AndroidX.Activity;
using Erinnerfant.Platforms.Android.Services;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Home;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Navigation;
using Erinnerfant.Services.Theming;
using Microsoft.Extensions.Logging;

namespace Erinnerfant;

/// <summary>Main Android activity hosting the MAUI app.</summary>
/// <remarks>
/// Back navigation, including the Android 11+ back gesture and predictive back, goes through the AndroidX
/// <c>OnBackPressedDispatcher</c> that <see cref="MauiAppCompatActivity"/> registers; this activity must not
/// override the deprecated <c>OnBackPressed</c>.
/// The fixed Java name is the target of the optional home launcher alias in <c>AndroidManifest.xml</c> (issue #30);
/// <see cref="LaunchMode.SingleTask"/> lets the home button return to this instance instead of starting a second one, and the
/// <c>MAIN</c> + <c>HOME</c> intent it delivers shows the start page (issue #52).
/// </remarks>
[Activity(
    Name = "at.erinnerfant.app.MainActivity",
    Theme = "@style/Erinnerfant.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTask,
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
        GetService<Platforms.Android.Services.AndroidKioskStatusBar>()?.Attach(this);

        // A restored activity still carries its launch intent, which was handled before.
        if (savedInstanceState is null)
        {
            ForwardCallNoteRequest(Intent);
            ForwardCardLaunchRequest(Intent);
            ForwardHomeButton(Intent);
        }
    }

    /// <inheritdoc />
    protected override void OnResume()
    {
        base.OnResume();

        // Wallpaper colors, font scale and contrast may have changed in the system settings meanwhile.
        GetService<IThemeService>()?.Refresh();
        GetService<IKioskService>()?.OnAppResumed();
        GetService<IKioskStatusService>()?.Start();
    }

    /// <inheritdoc />
    protected override void OnPause()
    {
        GetService<IKioskStatusService>()?.Stop();
        base.OnPause();
    }

    /// <inheritdoc />
    protected override void OnDestroy()
    {
        GetService<Platforms.Android.Services.AndroidKioskStatusBar>()?.Detach(this);
        base.OnDestroy();
    }

    /// <inheritdoc />
    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);

        // The pinning confirmation is a system dialog; the app regains the focus once it is answered.
        if (hasFocus)
        {
            GetService<IKioskStatusService>()?.Refresh();
        }
    }

    /// <inheritdoc />
    public override void OnConfigurationChanged(Configuration newConfig)
    {
        base.OnConfigurationChanged(newConfig);
        GetService<IThemeService>()?.Refresh();
    }

    /// <inheritdoc />
    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode == Platforms.Android.Services.AndroidCallDetectionAccess.RoleRequestCode)
        {
            GetService<Platforms.Android.Services.AndroidCallDetectionAccess>()?.OnRoleRequestResult(resultCode);
        }
    }

    /// <inheritdoc />
    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        ForwardCallNoteRequest(intent);
        ForwardCardLaunchRequest(intent);
        ForwardHomeButton(intent);
    }

    /// <inheritdoc />
    public override bool DispatchTouchEvent(MotionEvent? e)
    {
        // The window sees every touch before the views do. The swipe into the app drawer is recognized here, because a swipe
        // recognizer inside a scroll view is not reliably triggered on Android (issue #78); the views still get all touches.
        var handled = base.DispatchTouchEvent(e);
        try
        {
            AndroidTouchSwipeObserver.Observe(e, GetService<IHorizontalSwipeInput>(), Resources?.DisplayMetrics?.Density ?? 0);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            GetService<ILoggerFactory>()?.CreateLogger<MainActivity>().LogError(ex, "Observing the touch for swipes failed");
        }

        return handled;
    }

    private static T? GetService<T>()
        where T : class => IPlatformApplication.Current?.Services.GetService<T>();

    /// <summary>
    /// Shows the start page when the home button was pressed while Erinnerfant is the home app. Other launches, such as the
    /// notification, an app icon or the recent apps list, keep the page the user left.
    /// </summary>
    private static void ForwardHomeButton(Intent? intent)
    {
        if (intent is null
            || !HomeRoute.IsHomeButtonIntent(intent.Action, intent.Categories, intent.Flags.HasFlag(ActivityFlags.LaunchedFromHistory)))
        {
            return;
        }

        // Never throws; the activity must not wait for the navigation.
        _ = GetService<IHomeNavigationService>()?.GoHomeAsync();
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

        GetService<IPendingCallNoteCoordinator>()?.Request(callRecordId);
    }

    /// <summary>
    /// Hands a tap on the notification of a proactive card to the <see cref="IPendingCardLaunchCoordinator"/>; the UI
    /// opens the target of that card once the shell is shown (issue #86).
    /// </summary>
    private static void ForwardCardLaunchRequest(Intent? intent)
    {
        if (intent is null
            || intent.Flags.HasFlag(ActivityFlags.LaunchedFromHistory)
            || !CardLaunch.TryParse(intent.Action, intent.GetStringExtra(CardLaunch.CardIdExtra), out var cardId))
        {
            return;
        }

        GetService<IPendingCardLaunchCoordinator>()?.Request(cardId);
    }
}
