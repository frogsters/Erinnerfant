namespace Erinnerfant.Services.Apps;

/// <summary>
/// A notification another app currently shows in the status bar (issues #65, #116), as the notification listener reads it.
/// Title and text are never read.
/// </summary>
/// <param name="Key">The system key of the notification, unique while it is shown.</param>
/// <param name="PackageName">The package of the app that posted it.</param>
/// <param name="PostedAtUtc">When it was posted or last updated, in UTC.</param>
/// <param name="Category">The Android category, e.g. <c>missed_call</c>, or <c>null</c>.</param>
/// <param name="Number">The number of items the app says it stands for; 0 if it set none.</param>
/// <param name="IsOngoing">Whether it is an ongoing notification, e.g. music playback or a running download.</param>
/// <param name="IsGroupSummary">Whether it only summarizes a group of other notifications.</param>
public sealed record ActiveNotification(
    string Key,
    string PackageName,
    DateTime PostedAtUtc,
    string? Category,
    int Number,
    bool IsOngoing,
    bool IsGroupSummary)
{
    /// <summary>The Android category of a missed-call notification (<c>Notification.CATEGORY_MISSED_CALL</c>).</summary>
    public const string MissedCallCategory = "missed_call";

    /// <summary>Gets a value indicating whether it stands for something new the user has not seen yet, i.e. it is neither ongoing nor a group summary.</summary>
    public bool IsNews => !IsOngoing && !IsGroupSummary;

    /// <summary>Gets how many new items it stands for: its <see cref="Number"/>, at least 1.</summary>
    public int ItemCount => Math.Max(1, Number);

    /// <summary>Gets a value indicating whether the phone app reports missed calls with it.</summary>
    public bool IsMissedCall => IsNews && string.Equals(Category, MissedCallCategory, StringComparison.Ordinal);
}
