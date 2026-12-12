namespace Erinnerfant.Services.Dashboard;

/// <summary>
/// Chooses the friendly invitation of the Today card (issue #53). The text changes from day to day, so the card
/// never feels repetitive, and stays the same during one day.
/// </summary>
public interface ITodayPromptProvider
{
    /// <summary>Gets the invitation for <paramref name="state"/> on <paramref name="day"/>.</summary>
    /// <param name="state">The state of the card.</param>
    /// <param name="day">The local day, which selects the text.</param>
    /// <returns>The German invitation, or an empty string while the card needs none (<see cref="TodayCardState.HasNote"/>).</returns>
    string GetPrompt(TodayCardState state, DateOnly day);
}
