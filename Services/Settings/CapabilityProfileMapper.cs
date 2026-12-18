using Erinnerfant.Models;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// Default <see cref="ICapabilityProfileMapper"/> translating the five everyday capability areas
/// into concrete <see cref="AppSettings"/> values (issue #129).
/// </summary>
public sealed class CapabilityProfileMapper : ICapabilityProfileMapper
{
    /// <inheritdoc />
    public AppSettings Apply(AppSettings current, CapabilityProfile profile)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(profile);

        // 1. Vision drives base text scale and contrast.
        var visionScale = profile.Vision switch
        {
            CapabilityLevel.StrongSupport => TextScale.ExtraLarge,
            CapabilityLevel.SomeSupport => TextScale.Large,
            _ => TextScale.Normal,
        };

        var contrast = profile.Vision == CapabilityLevel.StrongSupport
            ? ContrastMode.High
            : current.Contrast == ContrastMode.High ? ContrastMode.System : current.Contrast;

        // 2. Dexterity ensures sufficiently large touch targets/spacing and avoids long-press gestures.
        var dexterityScale = profile.Dexterity switch
        {
            CapabilityLevel.StrongSupport => TextScale.ExtraLarge,
            CapabilityLevel.SomeSupport => TextScale.Large,
            _ => TextScale.Normal,
        };

        var textScale = MaxTextScale(visionScale, dexterityScale);

        // 3. Hearing drives spoken game instructions, chimes and card tones; gentle haptics stays helpful.
        var (autoRead, muteTones, greeting, gentleHaptics) = profile.Hearing switch
        {
            CapabilityLevel.SomeSupport => (true, false, AppOpenGreeting.Chime, true),
            CapabilityLevel.StrongSupport => (false, true, AppOpenGreeting.Off, true),
            _ => (false, false, AppOpenGreeting.Chime, true),
        };

        // 4. Memory & orientation drives start page simplicity and daily check-in density.
        var simpleView = profile.Memory == CapabilityLevel.StrongSupport
            || profile.PhoneExperience == CapabilityLevel.StrongSupport;

        var checkInsPerDay = profile.Memory switch
        {
            CapabilityLevel.Independent => 3,
            CapabilityLevel.StrongSupport => 5,
            _ => 4,
        };

        // 5. Phone experience & dexterity drive help button placement, tile interaction mode, place adding and Eli.
        var helpButtonStyle = profile.PhoneExperience == CapabilityLevel.Independent
            ? HelpButtonStyle.Compact
            : HelpButtonStyle.Prominent;

        var interactionMode = profile.Dexterity != CapabilityLevel.Independent
            || profile.PhoneExperience == CapabilityLevel.StrongSupport
            || simpleView
                ? InteractionMode.ButtonOnly
                : InteractionMode.Both;

        var placeAddPermission = profile.PhoneExperience == CapabilityLevel.StrongSupport
            ? PlaceAddPermission.Blocked
            : PlaceAddPermission.Automatic;

        var showTamagotchi = !simpleView && contrast != ContrastMode.High;

        // 6. Button presentation (issues #133, #134): Vision & PhoneExperience decide.
        var buttonPresentation = profile.Vision == CapabilityLevel.StrongSupport
            ? ButtonPresentation.TextOnly
            : profile.Vision == CapabilityLevel.Independent && profile.PhoneExperience == CapabilityLevel.Independent
                ? ButtonPresentation.IconWithLabel
                : ButtonPresentation.LargeIconWithLabel;

        return current with
        {
            TextScale = textScale,
            Contrast = contrast,
            AutoReadGameInstructions = autoRead,
            MuteCardTones = muteTones,
            AppOpenGreeting = greeting,
            GentleHaptics = gentleHaptics,
            SimpleView = simpleView,
            DailyCheckIns = true,
            CheckInsPerDay = checkInsPerDay,
            MorningRoutine = true,
            HelpButtonStyle = helpButtonStyle,
            InteractionMode = interactionMode,
            PlaceAddPermission = placeAddPermission,
            ShowTamagotchi = showTamagotchi,
            ButtonPresentation = buttonPresentation,
        };
    }

    /// <inheritdoc />
    public CapabilityProfile DeriveFrom(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var large = Rank(settings.TextScale) >= Rank(TextScale.Large);
        var extraLarge = Rank(settings.TextScale) >= Rank(TextScale.ExtraLarge);
        var vision = settings.Contrast == ContrastMode.High && extraLarge
            ? CapabilityLevel.StrongSupport
            : large ? CapabilityLevel.SomeSupport : CapabilityLevel.Independent;

        var hearing = settings.MuteCardTones || settings.AppOpenGreeting == AppOpenGreeting.Off
            ? CapabilityLevel.StrongSupport
            : settings.AutoReadGameInstructions ? CapabilityLevel.SomeSupport : CapabilityLevel.Independent;

        var dexterity = extraLarge && settings.InteractionMode == InteractionMode.ButtonOnly
            ? CapabilityLevel.StrongSupport
            : large || settings.InteractionMode == InteractionMode.ButtonOnly ? CapabilityLevel.SomeSupport : CapabilityLevel.Independent;

        var memory = settings.SimpleView
            ? (settings.CheckInsPerDay >= 5 ? CapabilityLevel.StrongSupport : CapabilityLevel.SomeSupport)
            : settings.CheckInsPerDay >= 4 ? CapabilityLevel.SomeSupport : CapabilityLevel.Independent;

        var phone = settings.PlaceAddPermission == PlaceAddPermission.Blocked
            ? CapabilityLevel.StrongSupport
            : settings.HelpButtonStyle == HelpButtonStyle.Prominent ? CapabilityLevel.SomeSupport : CapabilityLevel.Independent;

        return new CapabilityProfile(vision, hearing, dexterity, memory, phone);
    }

    /// <inheritdoc />
    public HomeScreenMode SuggestHomeScreenMode(CapabilityProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (profile.Memory == CapabilityLevel.StrongSupport)
        {
            return HomeScreenMode.LauncherAndKiosk;
        }

        if (profile.PhoneExperience == CapabilityLevel.StrongSupport)
        {
            return HomeScreenMode.Launcher;
        }

        return HomeScreenMode.None;
    }

    private static TextScale MaxTextScale(TextScale a, TextScale b) =>
        Rank(a) >= Rank(b) ? a : b;

    private static int Rank(TextScale scale) => scale switch
    {
        TextScale.ExtraSmall => 0,
        TextScale.Small => 1,
        TextScale.Normal => 2,
        TextScale.Large => 3,
        TextScale.ExtraLarge => 4,
        _ => 2,
    };
}
