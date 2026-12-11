namespace Erinnerfant.Services.Cards;

/// <summary>How a newly published card is announced, see <see cref="CardAlertPolicy"/>.</summary>
public enum CardAlertKind
{
    /// <summary>Silently: the tone is muted.</summary>
    None,

    /// <summary>The deep foreground tone, right away.</summary>
    Tone,

    /// <summary>The foreground tone, once the user stopped scrolling the card feed.</summary>
    DeferredTone,

    /// <summary>A system notification, as the app is in the background.</summary>
    Notification
}
