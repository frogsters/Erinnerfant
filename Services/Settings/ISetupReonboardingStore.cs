namespace Erinnerfant.Services.Settings;

/// <summary>
/// Remembers whether the one-time re-run of the setup assistant after an update has already been offered and closed (issue #129).
/// </summary>
public interface ISetupReonboardingStore
{
    /// <summary>The re-onboarding version introduced with the 7-step caregiver setup assistant.</summary>
    const int CurrentVersion = 1;

    /// <summary>Gets the highest re-onboarding version that was completed or kept, or 0 when none was.</summary>
    int CompletedVersion { get; }

    /// <summary>Marks the re-onboarding up to <see cref="CurrentVersion"/> as done, so it is never offered again.</summary>
    void MarkCompleted();
}
