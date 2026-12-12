using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Dashboard;

/// <summary>
/// Default <see cref="ITodayPromptProvider"/>: walks through a fixed list of texts of the app resources, one per
/// calendar day, starting over after the last one.
/// </summary>
public sealed class TodayPromptProvider : ITodayPromptProvider
{
    private static readonly IReadOnlyList<Func<string>> EmptyPrompts =
    [
        () => AppResources.TodayPromptEmpty1,
        () => AppResources.TodayPromptEmpty2,
        () => AppResources.TodayPromptEmpty3,
        () => AppResources.TodayPromptEmpty4,
        () => AppResources.TodayPromptEmpty5,
        () => AppResources.TodayPromptEmpty6,
        () => AppResources.TodayPromptEmpty7,
        () => AppResources.TodayPromptEmpty8
    ];

    private static readonly IReadOnlyList<Func<string>> InvitationPrompts =
    [
        () => AppResources.TodayPromptInvite1,
        () => AppResources.TodayPromptInvite2,
        () => AppResources.TodayPromptInvite3,
        () => AppResources.TodayPromptInvite4,
        () => AppResources.TodayPromptInvite5
    ];

    /// <summary>Gets the number of texts for an empty day.</summary>
    public static int EmptyPromptCount => EmptyPrompts.Count;

    /// <summary>Gets the number of texts for a day with entries but without a personal note.</summary>
    public static int InvitationPromptCount => InvitationPrompts.Count;

    /// <summary>Gets the position of the text of <paramref name="day"/> in a list of <paramref name="count"/> texts.</summary>
    /// <param name="day">The local day.</param>
    /// <param name="count">The number of texts; must be positive.</param>
    public static int GetIndex(DateOnly day, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        return day.DayNumber % count;
    }

    /// <inheritdoc />
    public string GetPrompt(TodayCardState state, DateOnly day) => state switch
    {
        TodayCardState.Empty => EmptyPrompts[GetIndex(day, EmptyPrompts.Count)](),
        TodayCardState.NoNote => InvitationPrompts[GetIndex(day, InvitationPrompts.Count)](),
        _ => string.Empty
    };
}
