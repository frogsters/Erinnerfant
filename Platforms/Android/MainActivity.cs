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
using Erinnerfant.Services.HomeWidgets;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Navigation;
using Erinnerfant.Services.Phone;
using Erinnerfant.Services.Photos.Maui;
using Erinnerfant.Services.Security;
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
    // Shared images arrive in this instance through OnNewIntent while it runs (issue #105).
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
[IntentFilter([Intent.ActionSend], Categories = [Intent.CategoryDefault], DataMimeType = "image/*")]
// The default phone app must handle dialing requests and tel: links (issue #97); they open the dialpad of the phone page.
[IntentFilter([Intent.ActionDial], Categories = [Intent.CategoryDefault])]
[IntentFilter([Intent.ActionDial, Intent.ActionView], Categories = [Intent.CategoryDefault, Intent.CategoryBrowsable], DataScheme = "tel")]
[IntentFilter([Intent.ActionSendMultiple], Categories = [Intent.CategoryDefault], DataMimeType = "image/*")]
// Shared browser links arrive via Android Share (ACTION_SEND, text/plain) and open the caregiver save-shortcut flow (issue #161).
[IntentFilter([Intent.ActionSend], Categories = [Intent.CategoryDefault], DataMimeType = "text/plain", Label = "Als Startseiten-Symbol")]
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
            ForwardSharedPhotos(Intent);
            ForwardSharedLink(Intent);
            ForwardDialRequest(Intent);
        }
        else
        {
            _homeIntents.Restore(savedInstanceState.GetStringArray(HandledHomeIntentsKey));
        }

        // A home press is handled even when the activity is recreated with a saved state, but each intent only once
        // (issue #147).
        ForwardHomeButton(Intent);
    }

    /// <inheritdoc />
    protected override void OnResume()
    {
        base.OnResume();

        // Wallpaper colors, font scale and contrast may have changed in the system settings meanwhile.
        GetService<IThemeService>()?.Refresh();
        GetService<IKioskService>()?.OnAppResumed();
        GetService<IKioskStatusService>()?.Start();

        // The start page clock may have stood still while the device slept (issue #108).
        GetService<Platforms.Android.Services.Clock.AndroidSystemClockMonitor>()?.NotifyAppResumed();

        // Picks up a permission granted in the system settings and alarms cleared by an app update (issue #106).
        _ = RescheduleAlarmsAsync();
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
        else if (requestCode == Platforms.Android.Services.Phone.AndroidDefaultDialerService.RoleRequestCode)
        {
            GetService<Platforms.Android.Services.Phone.AndroidDefaultDialerService>()?.OnRoleRequestResult(resultCode);
        }
    }

    /// <inheritdoc />
    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        ForwardCallNoteRequest(intent);
        ForwardCardLaunchRequest(intent);
        ForwardHomeButton(intent);
        ForwardSharedPhotos(intent);
        ForwardSharedLink(intent);
        ForwardDialRequest(intent);
    }

    /// <inheritdoc />
    public override bool DispatchTouchEvent(MotionEvent? e)
    {
        // The window sees every touch before the views do. The swipe into the app drawer is recognized here, because a swipe
        // recognizer inside a scroll view is not reliably triggered on Android (issue #78); the views still get all touches.
        // While the drawer follows the finger (issue #156), the rest of the touch stays with the drawer instead.
        var drawerTookTouch = false;
        try
        {
            drawerTookTouch = FollowDrawerDrag(e);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            GetService<ILoggerFactory>()?.CreateLogger<MainActivity>().LogError(ex, "Following the touch for the app drawer failed");
        }

        var handled = drawerTookTouch || base.DispatchTouchEvent(e);
        try
        {
            // Every new touch keeps an open caregiver mode alive (issue #109).
            if (e?.ActionMasked == MotionEventActions.Down)
            {
                GetService<IUserActivityMonitor>()?.ReportActivity();
            }

            AndroidTouchSwipeObserver.Observe(e, GetService<IHorizontalSwipeInput>(), Resources?.DisplayMetrics?.Density ?? 0);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            GetService<ILoggerFactory>()?.CreateLogger<MainActivity>().LogError(ex, "Observing the touch for swipes failed");
        }

        return handled;
    }

    /// <summary>
    /// Offers the touch to the <see cref="IDrawerDragInput"/> before the views get it (issue #156). Returns <c>true</c> when
    /// the drawer follows the finger and the views must not receive the event; when the drag starts, the views beneath get a
    /// cancel so no tap, long press or scrolling follows.
    /// </summary>
    private bool FollowDrawerDrag(MotionEvent? e)
    {
        var density = Resources?.DisplayMetrics?.Density ?? 0;
        if (e is null || density <= 0 || GetService<IDrawerDragInput>() is not { } input || !input.HasHost)
        {
            return false;
        }

        TouchPhase? phase = e.ActionMasked switch
        {
            MotionEventActions.Down => TouchPhase.Down,
            MotionEventActions.Move => TouchPhase.Move,
            MotionEventActions.Up => TouchPhase.Up,
            MotionEventActions.PointerDown or MotionEventActions.Cancel => TouchPhase.Cancel,
            _ => null
        };
        if (phase is not { } touchPhase)
        {
            return false;
        }

        var taken = input.Feed(touchPhase, e.RawX / density, e.RawY / density, e.EventTime, out var dragStarted);
        if (dragStarted)
        {
            var cancel = MotionEvent.Obtain(e);
            if (cancel is not null)
            {
                cancel.Action = MotionEventActions.Cancel;
                base.DispatchTouchEvent(cancel);
                cancel.Recycle();
            }
        }

        return taken;
    }

    /// <inheritdoc />
    public override bool DispatchKeyEvent(KeyEvent? e)
    {
        // Typing on a keyboard counts as activity like a touch (issue #109).
        if (e?.Action == KeyEventActions.Down)
        {
            GetService<IUserActivityMonitor>()?.ReportActivity();
        }

        return base.DispatchKeyEvent(e);
    }

    /// <summary>
    /// Takes images shared from the gallery, WhatsApp or other apps (issue #105) and hands them to the
    /// <see cref="SharedPhotoCoordinator"/>, which adds them to the own-photo pool or asks for the caregiver PIN first.
    /// </summary>
    private void ForwardSharedLink(Intent? intent)
    {
        if (intent is null
            || intent.Flags.HasFlag(ActivityFlags.LaunchedFromHistory)
            || !string.Equals(intent.Action, Intent.ActionSend, StringComparison.Ordinal)
            || intent.Type is null
            || !intent.Type.StartsWith("text/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var sharedText = intent.GetStringExtra(Intent.ExtraText);
        var sharedSubject = intent.GetStringExtra(Intent.ExtraSubject);

        // Clear action so activity recreation does not replay the shared link.
        intent.SetAction(null);
        GetService<IPendingSharedLinkStore>()?.SetExternalShare(sharedText, sharedSubject);
    }

    private void ForwardSharedPhotos(Intent? intent)
    {
        if (intent is null
            || intent.Flags.HasFlag(ActivityFlags.LaunchedFromHistory)
            || !Platforms.Android.Services.Photos.AndroidSharedPhotoReader.IsShareIntent(intent))
        {
            return;
        }

        // The same intent must not be imported twice, e.g. after the activity is recreated.
        intent.SetAction(null);
        _ = ImportSharedPhotosAsync(intent);
    }

    private static async Task ImportSharedPhotosAsync(Intent intent)
    {
        try
        {
            var reader = GetService<Platforms.Android.Services.Photos.AndroidSharedPhotoReader>();
            var coordinator = GetService<SharedPhotoCoordinator>();
            if (reader is null || coordinator is null)
            {
                return;
            }

            var files = await reader.ReadAsync(intent);
            await MainThread.InvokeOnMainThreadAsync(() => coordinator.HandleAsync(files));
        }
        catch (Exception ex)
        {
            GetService<ILoggerFactory>()?.CreateLogger<MainActivity>().LogError(ex, "Receiving shared photos failed");
        }
    }

    private static async Task RescheduleAlarmsAsync()
    {
        try
        {
            if (GetService<Erinnerfant.Services.Clock.IAlarmService>() is { } alarms)
            {
                await alarms.RescheduleAsync();
            }
        }
        catch (Exception ex)
        {
            GetService<ILoggerFactory>()?.CreateLogger<MainActivity>().LogError(ex, "Rescheduling the alarms failed");
        }
    }

    private static T? GetService<T>()
        where T : class => IPlatformApplication.Current?.Services.GetService<T>();

    private const string HandledHomeIntentsKey = "at.erinnerfant.app.handled_home_intents";

    private static readonly HomeIntentTracker _homeIntents = new();

    /// <inheritdoc />
    protected override void OnSaveInstanceState(Bundle outState)
    {
        base.OnSaveInstanceState(outState);
        outState.PutStringArray(HandledHomeIntentsKey, _homeIntents.Save());
    }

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

        // Consume the intent: the same intent must not reset the app again after the activity is recreated.
        if (!_homeIntents.TryMarkHandled(HomeIntentTracker.KeyOf(Java.Lang.JavaSystem.IdentityHashCode(intent), intent.Action)))
        {
            return;
        }

        intent.RemoveCategory(Intent.CategoryHome);

        // Never throws; the activity must not wait for the navigation.
        _ = GetService<IHomeNavigationService>()?.GoHomeAsync();
    }

    /// <summary>
    /// Hands a dialing request of another app or a tapped <c>tel:</c> link to the <see cref="IPendingDialCoordinator"/>; the UI
    /// shows the number on the dialpad of the phone page once the shell is shown (issue #97).
    /// </summary>
    private static void ForwardDialRequest(Intent? intent)
    {
        if (intent is null
            || intent.Flags.HasFlag(ActivityFlags.LaunchedFromHistory)
            || !DialRequest.TryParse(intent.Action, intent.Data?.Scheme, intent.Data?.SchemeSpecificPart, out var number))
        {
            return;
        }

        GetService<IPendingDialCoordinator>()?.Request(number);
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
