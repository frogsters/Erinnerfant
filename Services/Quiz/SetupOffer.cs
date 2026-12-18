namespace Erinnerfant.Services.Quiz;

/// <summary>What the start page offers regarding setup (issues #85, #94, #129).</summary>
public enum SetupOffer
{
    /// <summary>Nothing; the start page loads normally.</summary>
    None,

    /// <summary>The first setup, because the name or date of birth of the primary person is missing.</summary>
    FirstSetup,

    /// <summary>The one-time re-run of the new setup assistant for an installation that was already set up.</summary>
    Reonboarding,
}
