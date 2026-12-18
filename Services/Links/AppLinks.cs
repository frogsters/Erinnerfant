namespace Erinnerfant.Services.Links;

/// <summary>Public web addresses the app links to (issue #102).</summary>
public static class AppLinks
{
    /// <summary>Gets the public privacy policy of Erinnerfant, the same address as in the Play Store listing.</summary>
    public static Uri PrivacyPolicy { get; } = new("https://zdlry.app/erinnerfant/datenschutz/");

    /// <summary>Gets the email address for caregiver feedback and ideas (issue #129).</summary>
    public const string FeedbackEmail = "erinnerfant@zdlry.app";
}
